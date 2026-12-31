
using Eats.Ingestion.Workday.Application.JobSources;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Eats.Ingestion.Host.Endpoints;
public static class JobSourceApi
{
    public static RouteGroupBuilder MapJobSourceApi(this RouteGroupBuilder group)
    {
        group.MapGet("/", List);

        return group;
    }


    public static async Task<Ok<IReadOnlyList<JobSourceDto>>> List(IJobSourceService svc, string? companyName)
    {
        var sources = !string.IsNullOrWhiteSpace(companyName)
            ? await svc.GetByCompanyName(companyName)
            : await svc.GetAll();
        return TypedResults.Ok(sources);
    
    }
}