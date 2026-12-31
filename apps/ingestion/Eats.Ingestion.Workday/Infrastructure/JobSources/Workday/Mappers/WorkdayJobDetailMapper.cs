using Eats.Ingestion.Workday.Domain.JobPosts;
using Eats.Ingestion.Workday.Infrastructure.JobSources.Workday.Contracts;
using Ganss.Xss;

namespace Eats.Ingestion.Workday.Infrastructure.JobSources.Workday.Mappers;

public sealed class WorkdayJobDetailMapper
{
    private readonly HtmlSanitizer sanitizer = new();

    public WorkdayJobDetailMapper()
    {
        sanitizer.AllowedTags.Add("img");
        sanitizer.AllowedAttributes.Add("target");
        sanitizer.AllowedAttributes.Add("src");
        sanitizer.AllowedAttributes.Add("alt");
    }

    public JobPostDetailDiscovery Map(WorkdayJobDetailsApiResponse response)
    {
        var posting = response.JobPostingInfo;
        var locations = new List<JobPostLocation>();
        if (!string.IsNullOrWhiteSpace(posting.Location))
        {
            locations.Add(new JobPostLocation
            {
                City = posting.Location,
                Country = posting.Country?.Descriptor,
            });
        }

        locations.AddRange(
            (posting.AdditionalLocations ?? [])
                .Where(location => !string.IsNullOrWhiteSpace(location))
                .Select(location => new JobPostLocation { City = location }));

        var distinctLocations = locations
            .DistinctBy(location => $"{location.City ?? ""}|{location.State ?? ""}|{location.Country ?? ""}")
            .ToArray();
        var description = NormalizeHtml(sanitizer.Sanitize(posting.JobDescription ?? string.Empty));

        return new JobPostDetailDiscovery(
            description,
            posting.JobReqId,
            posting.Title ?? string.Empty,
            posting.RemoteType,
            posting.TimeType,
            distinctLocations,
            FetchedAt: DateTime.UtcNow);
    }

    private static string NormalizeHtml(string html)
    {
        return WorkdayRegexCompileTimeHelpers.HeadingRegex().Replace(
            html,
            match =>
            {
                var attributes = match.Groups[2].Value;
                var content = WorkdayRegexCompileTimeHelpers.BoldTagRegex().Replace(match.Groups[3].Value, string.Empty);
                return $"<h5{attributes}>{content}</h5>";
            });
    }
}