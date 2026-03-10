using Microsoft.AspNetCore.Mvc;
using VideoThumbnailGenerator.Api.Models;
using VideoThumbnailGenerator.Api.Services;

namespace VideoThumbnailGenerator.Api.Controllers;

[ApiController]
[Route("api")]
public class JobController : ControllerBase
{
    private readonly IJobStore _jobStore;
    private readonly IBackgroundJobQueue _jobQueue;
    private readonly ILogger<JobController> _logger;

    public JobController(IJobStore jobStore, IBackgroundJobQueue jobQueue, ILogger<JobController> logger)
    {
        _jobStore = jobStore;
        _jobQueue = jobQueue;
        _logger = logger;
    }

    [HttpPost("generate")]
    [RequestSizeLimit(500_000_000)]
    public async Task<IActionResult> Generate([FromForm] IFormFile? video, [FromForm] string? url)
    {
        Job job;

        if (video is not null && video.Length > 0)
        {
            var uploadsDir = Path.Combine(Path.GetTempPath(), "video-thumbnails", "uploads");
            Directory.CreateDirectory(uploadsDir);

            var ext = Path.GetExtension(video.FileName);
            var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".mp4", ".webm", ".mov", ".mkv", ".avi" };
            if (!allowed.Contains(ext))
            {
                return BadRequest(new { error = $"File type '{ext}' is not supported. Allowed: {string.Join(", ", allowed)}" });
            }

            var filePath = Path.Combine(uploadsDir, $"{Guid.NewGuid():N}{ext}");

            await using var stream = new FileStream(filePath, FileMode.Create);
            await video.CopyToAsync(stream);

            job = _jobStore.CreateJob(filePath, "upload", fileName: video.FileName);
            _logger.LogInformation("Created upload job {JobId} for file {File}", job.Id, video.FileName);
        }
        else if (!string.IsNullOrWhiteSpace(url))
        {
            var hostName = Uri.TryCreate(url, UriKind.Absolute, out var uri) ? uri.Host : url;
            job = _jobStore.CreateJob(url, "url", url, hostName);
            _logger.LogInformation("Created URL job {JobId} for {Url}", job.Id, url);
        }
        else
        {
            return BadRequest(new { error = "Provide either a video file or a URL" });
        }

        _jobQueue.QueueJob(job.Id);

        return Accepted(new { jobId = job.Id });
    }

    [HttpPost("generate-json")]
    public IActionResult GenerateFromJson([FromBody] GenerateRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Url))
        {
            return BadRequest(new { error = "URL is required" });
        }

        var hostName = Uri.TryCreate(request.Url, UriKind.Absolute, out var uri) ? uri.Host : request.Url;
        var job = _jobStore.CreateJob(request.Url, "url", request.Url, hostName);
        _logger.LogInformation("Created URL job {JobId} for {Url}", job.Id, request.Url);

        _jobQueue.QueueJob(job.Id);

        return Accepted(new { jobId = job.Id });
    }

    [HttpGet("status/{jobId}")]
    public IActionResult GetStatus(string jobId)
    {
        var job = _jobStore.GetJob(jobId);
        if (job is null) return NotFound(new { error = "Job not found" });

        return Ok(new JobStatusResponse
        {
            Status = job.StatusText,
            Error = job.Error
        });
    }

    [HttpGet("jobs")]
    public IActionResult ListJobs()
    {
        var jobs = _jobStore.GetCompletedJobs();
        return Ok(jobs.Select(j => new
        {
            jobId = j.Id,
            fileName = j.FileName,
            originalUrl = j.OriginalUrl,
            videoSource = j.VideoSource,
            duration = j.Duration,
            createdAt = j.CreatedAt
        }));
    }
}
