namespace VideoThumbnailGenerator.Api.Models;

public class Job
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Status { get; set; } = "pending";
    public string? Error { get; set; }
    public string? VideoPath { get; set; }
    public string VideoSource { get; set; } = "url";
    public string? OriginalUrl { get; set; }
    public string? SpritePath { get; set; }
    public string? VttPath { get; set; }
    public string? OutputDir { get; set; }
    public double Duration { get; set; }
    public int Interval { get; set; }
    public string? FileName { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
