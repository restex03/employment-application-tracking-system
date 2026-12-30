using Eats.Ingestion.Application.JobPostDiscovery;
using Eats.Ingestion.Application.JobPostSync;
using Eats.Ingestion.Application.JobPostSync.Screeners.JobDetails;
using Eats.Ingestion.Application.JobPostSync.Screeners.JobPosts;
using Microsoft.FeatureManagement;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddFeatureManagement();
        services.AddScoped<ITaskQueueService, ITaskQueueService.TaskQueueService>();
        services.AddScoped<IJobSourceService, IJobSourceService.JobSourceService>();
        services.AddScoped<IJobPostSyncService, IJobPostSyncService.JobPostSyncService>();
        services.AddScoped<IJobPostService, IJobPostService.JobPostService>();
        services.AddScoped<IJobScreenService, JobScreenService>(sp => new JobScreenService([
            new IJobPostScreener.LocationScreener(),
            new IJobPostScreener.UriPathScreener(),
            new IJobPostScreener.TitleScreener(),    
        ], [
            new IJobDetailScreener.LocationScreener()
        ]));

        services.AddSingleton<IJobPostDiscoveryServiceFactory, IJobPostDiscoveryServiceFactory.JobPostDiscoveryServiceFactory>();

        return services;
    }
}