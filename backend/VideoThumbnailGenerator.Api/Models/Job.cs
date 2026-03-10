using System.Text.Json.Serialization;

namespace VideoThumbnailGenerator.Api.Models;

public enum JobStatus
{
    Pending,
    Processing,
    Done,
    Error
}

public class Job
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    [JsonInclude]
    public JobStatus Status { get; private set; } = JobStatus.Pending;
    [JsonInclude]
    public string? Error { get; private set; }
    public string? VideoPath { get; set; }
    public string VideoSource { get; set; } = "url";
    public string? OriginalUrl { get; set; }
    [JsonInclude]
    public string? SpritePath { get; private set; }
    [JsonInclude]
    public string? VttPath { get; private set; }
    public string? OutputDir { get; set; }
    public double Duration { get; set; }
    public int Interval { get; set; }
    public string? FileName { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Convenience property for serialization/API compatibility
    public string StatusText => Status switch
    {
        JobStatus.Pending => "pending",
        JobStatus.Processing => "processing",
        JobStatus.Done => "done",
        JobStatus.Error => "error",
        _ => "unknown"
    };

    public void MarkProcessing()
    {
        Status = JobStatus.Processing;
    }

    public void MarkDone(string spritePath, string vttPath)
    {
        SpritePath = spritePath;
        VttPath = vttPath;
        Status = JobStatus.Done;
    }

    public void MarkError(string error)
    {
        Error = error;
        Status = JobStatus.Error;
    }
}
