using Eats.Ingestion.Host.Endpoints;
using Eats.Ingestion.Host.Workers;
using Eats.Ingestion.Workday.Configuration;
using Microsoft.FeatureManagement;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddLoggingServices(builder.Configuration, builder.Environment);
builder.Services.AddFeatureManagement();

// Add Workday Ingestion Services
builder.Services.AddWorkdayModule(builder.Configuration);

// Add Ingestion Consolidation Services
builder.Services.AddConsolidationModule(builder.Configuration);

// Hosted Services
builder.Services.AddHostedService<JobSynchronizer>();
builder.Services.AddHostedService<JobSynchronizerTaskScheduler>();
builder.Services.AddHostedService<JobDetailHydrator>();


var app = builder.Build();


// Migrations
await app.Services.InitializeWorkdayDatabaseAsync();
await app.Services.InitializeConsolidationDatabaseAsync();

// Seed Workday Database
await app.Services.SeedMissingWorkdaySourcesAsync(app.Configuration, app.Lifetime.ApplicationStopping);


// Map Endpoints

app.MapGroup("/api/ingestion/jobPosts")
    .MapJobPostApi()
    .WithTags("JobPosts");

app.MapGroup("/api/ingestion/jobSources")
    .MapJobSourceApi()
    .WithTags("JobSources");

app.MapGroup("/api/ingestion/discovery")
    .MapDiscoveryApi()
    .WithTags("Discovery");

app.MapGroup("/api/ingestion/queueTasks")
    .MapTaskQueueApi()
    .WithTags("QueueTasks");

app.MapGroup("/health")
    .MapHealthCheckEndpoints()
    .WithTags("HealthChecks");


app.Run();