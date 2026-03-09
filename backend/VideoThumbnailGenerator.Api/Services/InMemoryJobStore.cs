using System.Collections.Concurrent;
using VideoThumbnailGenerator.Api.Models;

namespace VideoThumbnailGenerator.Api.Services;

public class InMemoryJobStore : IJobStore
{
    private readonly ConcurrentDictionary<string, Job> _jobs = new();

    public Job CreateJob(string videoPath, string source, string? originalUrl = null)
    {
        var job = new Job
        {
            VideoPath = videoPath,
            VideoSource = source,
            OriginalUrl = originalUrl
        };

        var outputDir = Path.Combine(Path.GetTempPath(), "video-thumbnails", job.Id);
        Directory.CreateDirectory(outputDir);
        job.OutputDir = outputDir;

        _jobs[job.Id] = job;
        return job;
    }

    public Job? GetJob(string id) => _jobs.GetValueOrDefault(id);

    public void UpdateJob(string id, Action<Job> update)
    {
        if (_jobs.TryGetValue(id, out var job))
        {
            update(job);
        }
    }
}
