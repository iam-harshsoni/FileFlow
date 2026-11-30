using Hangfire;
using Microsoft.Extensions.Options;
using Scalar.AspNetCore;
using System.Text.Json.Serialization;
using Uploads.Api.Extensions;
using Uploads.Api.Hubs;
using Uploads.Api.Middleware;
using Uploads.Api.Services;
using Uploads.Core.Interfaces;
using Uploads.Core.Options;
using Uploads.Infrastructure;
using Uploads.Infrastructure.Jobs;
using Uploads.Infrastructure.Scanning;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

var connectionString = config.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Database connection string 'Default' is not configured.");

// Add services to the container.

builder.Services
    .AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddOpenApi();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

builder.Services
    .AddAngularCors(config)
    .AddUploadOptions(config)
    .AddInfrastructure(connectionString)
    .AddRealtimeNotifications()
    .AddBackgroundJobs(config, connectionString);

// TODO: replace with the YARA scanner.
// Registered only in Development, so production can never skip scanning by mistake.
// Without a real scanner in production, the scan job fails and no file reaches the clean container.
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddSingleton<IMalwareScanner, DevAllowAllScanner>();
}

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi

var app = builder.Build();

// Containers must exist before the first upload.
using (var scope = app.Services.CreateScope())
{
    var storage = scope.ServiceProvider.GetRequiredService<IBlobStorage>();
    await storage.EnsureContainersAsync(CancellationToken.None);
}

var cleanup = app.Services.GetRequiredService<IOptions<CleanupOptions>>().Value;
JobSchedule.Register(app.Services.GetRequiredService<IRecurringJobManager>(), cleanup.TimeZone);

app.UseExceptionHandler();
// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapHangfireDashboard("/hangfire");

    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.WithTitle("Large-File-Upload")
            .WithTheme(ScalarTheme.BluePlanet)
            .WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient);
    });
}

app.UseHttpsRedirection();
app.UseCors();
app.UseAuthorization();

app.MapControllers();
app.MapHub<NotificationHub>("/hubs/notifications");

app.Run();
