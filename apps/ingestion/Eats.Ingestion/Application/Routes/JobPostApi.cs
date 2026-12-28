using Eats.Ingestion.Application.JobPosts.Models;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Eats.Ingestion.Application.Routes;
public static class JobPostApi
{
    public static RouteGroupBuilder MapJobPostApi(this RouteGroupBuilder group)
    {
        group.MapGet("/from-date", ListFromDate)
            .WithDescription("Returns { data, totalCount } for job posts from the specified date (includes the specified date).");
            

        return group;
    }

    public static async Task<Ok<JobPostListResponse>> ListFromDate([AsParameters] JobPostSyncQuery query, IJobPostService jobPostService, CancellationToken ct)
    {
        var result = await jobPostService.GetFromDateAsync(query, ct);
        var count = result.Count;
        var response = new JobPostListResponse(result, count);
        return TypedResults.Ok(response);
    }
}