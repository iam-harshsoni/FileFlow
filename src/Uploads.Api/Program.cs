using Scalar.AspNetCore;
using System.Text.Json.Serialization;
using Uploads.Api.Middleware;
using Uploads.Api.Services;
using Uploads.Core.Interfaces;
using Uploads.Core.Options;
using Uploads.Infrastructure;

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
        .WithOrigins(origins)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials()));

//Fail at startup if config is wrong, not at first upload
builder.Services
    .AddOptions<UploadOptions>()
    .Bind(builder.Configuration.GetSection(UploadOptions.SectionName))
    .Validate(x => x.MaxFileSizeBytes > 0 && x.AllowedExtensions.Length > 0, "Upload settings are invalid")
    .ValidateOnStart();

builder.Services
    .AddOptions<BlobStorageOptions>()
    .Bind(builder.Configuration.GetSection(BlobStorageOptions.SectionName))
    .Validate(x => !string.IsNullOrWhiteSpace(x.ConnectionString) || !string.IsNullOrWhiteSpace(x.AccountUrl), "Set BlobStorage:ConnectionString or BlobStorage:AccountUrl.")
    .Validate(o => o.BlockSizeBytes is >= 1_048_576 and <= 104_857_600, "BlobSizeBytes must be between 1 MB and 100 MB.")
    .Validate(o => o.SasMinutes is >= 0 and <= 60, "SasMinutes must be between 1 and 60.");

builder.Services
    .AddOptions<CleanUpOptions>()
    .Bind(builder.Configuration.GetSection(CleanUpOptions.SectionName));

#region DbContextDI
string connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Database connection string 'Default' is not configured ");
builder.Services.AddInfrastructure(connectionString);
#endregion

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
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.WithTitle("Vasant-Roadlines")
            .WithTheme(ScalarTheme.BluePlanet)
            .WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient);
    });
}

app.UseHttpsRedirection();

app.UseCors();

app.UseAuthorization();

app.MapControllers();

app.Run();
