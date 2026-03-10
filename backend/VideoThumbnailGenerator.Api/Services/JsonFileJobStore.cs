using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization;
using VideoThumbnailGenerator.Api.Models;

namespace VideoThumbnailGenerator.Api.Services;

public class JsonFileJobStore : IJobStore
{
    private readonly ConcurrentDictionary<string, Job> _jobs = new();
    private readonly string _basePath;
    private readonly string _metadataPath;
    private readonly object _fileLock = new();
    private readonly ILogger<JsonFileJobStore> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public JsonFileJobStore(ILogger<JsonFileJobStore> logger)
    {
        _logger = logger;
        _basePath = Path.Combine(Path.GetTempPath(), "video-thumbnails");
        _metadataPath = Path.Combine(_basePath, "jobs.json");
        Directory.CreateDirectory(_basePath);
        LoadFromDisk();
    }

    public Job CreateJob(string videoPath, string source, string? originalUrl = null, string? fileName = null)
    {
        var job = new Job
        {
            VideoPath = videoPath,
            VideoSource = source,
            OriginalUrl = originalUrl,
            FileName = fileName
        };

        var outputDir = Path.Combine(_basePath, job.Id);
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
            if (job.Status is JobStatus.Done or JobStatus.Error)
            {
                PersistToDisk();
            }
        }
    }

    public IReadOnlyList<Job> GetCompletedJobs()
    {
        return _jobs.Values
            .Where(j => j.Status == JobStatus.Done)
            .OrderByDescending(j => j.CreatedAt)
            .ToList();
    }

    private void LoadFromDisk()
    {
        if (!File.Exists(_metadataPath))
        {
            _logger.LogInformation("No jobs.json found, starting fresh");
            return;
        }

        try
        {
            var json = File.ReadAllText(_metadataPath);
            var jobs = JsonSerializer.Deserialize<List<Job>>(json, JsonOptions);
            if (jobs is null) return;

            var loaded = 0;
            foreach (var job in jobs)
            {
                var spriteExists = job.SpritePath is not null && File.Exists(job.SpritePath);
                var vttExists = job.VttPath is not null && File.Exists(job.VttPath);

                if (spriteExists && vttExists)
                {
                    _jobs[job.Id] = job;
                    loaded++;
                }
            }
            _logger.LogInformation("Loaded {Count} jobs from disk", loaded);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to load jobs.json, starting fresh");
        }
    }

    private void PersistToDisk()
    {
        lock (_fileLock)
        {
            try
            {
                var completedJobs = _jobs.Values
                    .Where(j => j.Status == JobStatus.Done)
                    .OrderByDescending(j => j.CreatedAt)
                    .ToList();

                var json = JsonSerializer.Serialize(completedJobs, JsonOptions);
                File.WriteAllText(_metadataPath, json);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to persist jobs.json");
            }
        }
    }
}
