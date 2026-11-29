using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.SignalR;
using Scalar.AspNetCore;
using System.Text.Json.Serialization;
using Uploads.Api.Hubs;
using Uploads.Api.Middleware;
using Uploads.Api.Services;
using Uploads.Core.Interfaces;
using Uploads.Core.Options;
using Uploads.Infrastructure;
using Uploads.Infrastructure.Jobs;
using Uploads.Infrastructure.Scanning;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services
    .AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

//CQRS for angular app. Credentials are needed later for SignalR
var origins = builder.Configuration.GetSection("AllowedOrigins").Get<string?[]>() ?? [];
builder.Services.AddCors(o =>
    o.AddDefaultPolicy(p => p
        .WithOrigins(origins!)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials()));

//Fail at startup if config is wrong, not at first upload
builder.Services
    .AddOptions<UploadOptions>()
    .Bind(builder.Configuration.GetSection(UploadOptions.SectionName))
    .Validate(
        x => x.MaxFileSizeBytes > 0,
        $"Invalid MaxFileSizeBytes: configuration value must be greater than zero")
    .Validate(
        x => x.AllowedExtensions is { Length: > 0 },
        "AllowedExtensions must contain at least one extension")
    .ValidateOnStart();

builder.Services
    .AddOptions<BlobStorageOptions>()
    .Bind(builder.Configuration.GetSection(BlobStorageOptions.SectionName))
    .Validate(x => !string.IsNullOrWhiteSpace(x.ConnectionString) || !string.IsNullOrWhiteSpace(x.AccountUrl), "Set BlobStorage:ConnectionString or BlobStorage:AccountUrl.")
    .Validate(o => o.BlockSizeBytes is >= 1_048_576 and <= 104_857_600, "BlobSizeBytes must be between 1 MB and 100 MB.")
    .Validate(o => o.SasMinutes is >= 0 and <= 60, "SasMinutes must be between 1 and 60.");

// These are the configurations for Workers
builder.Services.AddOptions<CleanupOptions>().Bind(builder.Configuration.GetSection(CleanupOptions.SectionName));
builder.Services.AddOptions<WorkerOptions>().Bind(builder.Configuration.GetSection(WorkerOptions.SectionName));

#region DbContextDI
string connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Database connection string 'Default' is not configured ");
builder.Services.AddInfrastructure(connectionString);
#endregion

// Real-time notification.
builder.Services.AddSignalR();
builder.Services.AddSingleton<IUserIdProvider, AppUserIdProvider>();
builder.Services.AddSingleton<INotificationSender, SignalRNotificationSender>();

// Must be registered before the Hangfire servers, so a broken scanner stops the app before any job runs.
//builder.Services.AddHostedService<ScannerStartupCheck>();

// Will replace it with YARA. Only in Development, so production can never skip scanning by mistake
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddSingleton<IMalwareScanner, DevAllowAllScanner>();
}

// Hangfire keeps its jobs in the same postgre database (schema "hangfire")
builder.Services.AddHangfire(config => config
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UsePostgreSqlStorage(o => o.UseNpgsqlConnection(connectionString))
    .UseFilter(new AutomaticRetryAttribute { Attempts = 5 }));


// One worker group per queue, so each kind of work can be scaled on its own.
var workers = builder.Configuration.GetSection(WorkerOptions.SectionName).Get<WorkerOptions>() ?? new WorkerOptions();

builder.Services.AddHangfireServer(o =>
{
    o.ServerName = "verify-worker";
    o.Queues = ["verify"];
    o.WorkerCount = workers.VerifyWorkers;
});

builder.Services.AddHangfireServer(o =>
{
    o.ServerName = "scan-worker";
    o.Queues = ["scan"];
    o.WorkerCount = workers.ScanWorkers;
});

builder.Services.AddHangfireServer(o =>
{
    o.ServerName = "notify-worker";
    o.Queues = ["notify"];
    o.WorkerCount = workers.NotifyWorker;
});

builder.Services.AddHangfireServer(o =>
{
    o.ServerName = "maintenance-worker";
    o.Queues = ["maintenance"];
    o.WorkerCount = 1;
});

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler();

// Containers must exist before the first upload.
using (var scope = app.Services.CreateScope())
{
    var storage = scope.ServiceProvider.GetRequiredService<IBlobStorage>();
    await storage.EnsureContainersAsync(CancellationToken.None);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapHangfireDashboard("/hangfire");

    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.WithTitle("Vasant-Roadlines")
            .WithTheme(ScalarTheme.BluePlanet)
            .WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient);
    });
}

JobSchedule.Register(
    app.Services.GetRequiredService<IRecurringJobManager>(),
    app.Configuration["Cleanup:TimeZone"] ?? "Asia/Kolkata");

app.UseHttpsRedirection();
app.UseCors();
app.UseAuthorization();
app.MapControllers();
app.MapHub<NotificationHub>("/hubs/notifications");

app.Run();
