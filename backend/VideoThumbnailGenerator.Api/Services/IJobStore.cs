using VideoThumbnailGenerator.Api.Models;

namespace VideoThumbnailGenerator.Api.Services;

public interface IJobStore
{
    Job CreateJob(string videoPath, string source, string? originalUrl = null, string? fileName = null);
    Job? GetJob(string id);
    void UpdateJob(string id, Action<Job> update);
    IReadOnlyList<Job> GetCompletedJobs();
}
