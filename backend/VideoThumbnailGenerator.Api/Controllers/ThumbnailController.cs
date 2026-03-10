using Microsoft.AspNetCore.Mvc;
using VideoThumbnailGenerator.Api.Models;
using VideoThumbnailGenerator.Api.Services;

namespace VideoThumbnailGenerator.Api.Controllers;

[ApiController]
[Route("api")]
public class ThumbnailController : ControllerBase
{
    private readonly IJobStore _jobStore;
    private readonly IVideoProcessingService _processingService;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<ThumbnailController> _logger;

    public ThumbnailController(
        IJobStore jobStore,
        IVideoProcessingService processingService,
        IHttpClientFactory httpClientFactory,
        ILogger<ThumbnailController> logger)
    {
        _jobStore = jobStore;
        _processingService = processingService;
        _httpClientFactory = httpClientFactory;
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

        _ = Task.Run(() => _processingService.ProcessJobAsync(job));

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

        _ = Task.Run(() => _processingService.ProcessJobAsync(job));

        return Accepted(new { jobId = job.Id });
    }

    [HttpGet("status/{jobId}")]
    public IActionResult GetStatus(string jobId)
    {
        var job = _jobStore.GetJob(jobId);
        if (job is null) return NotFound(new { error = "Job not found" });

        return Ok(new JobStatusResponse
        {
            Status = job.Status,
            Error = job.Error
        });
    }

    [HttpGet("thumbnails/{jobId}")]
    [HttpHead("thumbnails/{jobId}")]
    public IActionResult GetThumbnails(string jobId)
    {
        var job = _jobStore.GetJob(jobId);
        if (job is null) return NotFound();
        if (job.SpritePath is null || !System.IO.File.Exists(job.SpritePath)) return NotFound();

        return PhysicalFile(job.SpritePath, "image/jpeg", enableRangeProcessing: true);
    }

    [HttpGet("vtt/{jobId}")]
    [HttpHead("vtt/{jobId}")]
    public IActionResult GetVtt(string jobId)
    {
        var job = _jobStore.GetJob(jobId);
        if (job is null) return NotFound();
        if (job.VttPath is null || !System.IO.File.Exists(job.VttPath)) return NotFound();

        return PhysicalFile(job.VttPath, "text/vtt");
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

    [HttpGet("video/{jobId}")]
    [HttpHead("video/{jobId}")]
    public async Task<IActionResult> GetVideo(string jobId)
    {
        var job = _jobStore.GetJob(jobId);
        if (job is null) return NotFound();

        if (job.VideoSource == "upload")
        {
            if (job.VideoPath is null || !System.IO.File.Exists(job.VideoPath)) return NotFound();
            return PhysicalFile(job.VideoPath, "video/mp4", enableRangeProcessing: true);
        }

        // Serve local file paths directly (user provided a local path instead of a URL)
        if (job.VideoPath is not null && System.IO.File.Exists(job.VideoPath))
        {
            var ext = Path.GetExtension(job.VideoPath).ToLowerInvariant();
            var mime = ext switch
            {
                ".webm" => "video/webm",
                ".mkv" => "video/x-matroska",
                ".avi" => "video/x-msvideo",
                ".mov" => "video/quicktime",
                _ => "video/mp4"
            };
            return PhysicalFile(job.VideoPath, mime, enableRangeProcessing: true);
        }

        // Proxy remote URL
        var client = _httpClientFactory.CreateClient();
        var method = HttpMethod.Get;
        if (Request.Method == "HEAD") method = HttpMethod.Head;

        var proxyRequest = new HttpRequestMessage(method, job.OriginalUrl);

        // Forward range headers for seeking
        if (Request.Headers.ContainsKey("Range"))
        {
            proxyRequest.Headers.TryAddWithoutValidation("Range", Request.Headers["Range"].ToString());
        }

        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(proxyRequest, HttpCompletionOption.ResponseHeadersRead);
        }
        catch (HttpRequestException)
        {
            return StatusCode(502, new { error = "Failed to reach remote video" });
        }

        if (!response.IsSuccessStatusCode && response.StatusCode != System.Net.HttpStatusCode.PartialContent)
        {
            response.Dispose();
            return StatusCode((int)response.StatusCode, new { error = $"Remote returned {response.StatusCode}" });
        }

        var contentType = response.Content.Headers.ContentType?.ToString() ?? "video/mp4";
        var contentRange = response.Content.Headers.ContentRange;
        var contentLength = response.Content.Headers.ContentLength;

        Response.Headers["Accept-Ranges"] = "bytes";

        // Remote returned a partial content response (standard range response)
        if (response.StatusCode == System.Net.HttpStatusCode.PartialContent && contentRange is not null)
        {
            Response.StatusCode = 206;
            Response.Headers["Content-Range"] = contentRange.ToString();
            // Content-Length for a range response is the slice size, not total
            Response.Headers.ContentLength = contentLength
                ?? (contentRange.HasRange ? contentRange.To - contentRange.From + 1 : null);
        }
        // Some servers return 200 with Content-Range (non-standard, but forward it)
        else if (contentRange is not null)
        {
            Response.Headers["Content-Range"] = contentRange.ToString();
            if (contentLength is not null)
                Response.Headers.ContentLength = contentLength;
        }
        // Normal 200 full response
        else
        {
            if (contentLength is not null)
                Response.Headers.ContentLength = contentLength;
        }

        var stream = await response.Content.ReadAsStreamAsync();
        return new FileStreamResult(stream, contentType) { EnableRangeProcessing = false };
    }
}
