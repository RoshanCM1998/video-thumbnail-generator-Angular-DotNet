using Microsoft.AspNetCore.Mvc;
using VideoThumbnailGenerator.Api.Services;

namespace VideoThumbnailGenerator.Api.Controllers;

[ApiController]
[Route("api")]
public class VideoProxyController : ControllerBase
{
    private readonly IJobStore _jobStore;
    private readonly IHttpClientFactory _httpClientFactory;

    public VideoProxyController(IJobStore jobStore, IHttpClientFactory httpClientFactory)
    {
        _jobStore = jobStore;
        _httpClientFactory = httpClientFactory;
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
        var method = Request.Method == "HEAD" ? HttpMethod.Head : HttpMethod.Get;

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

        // Phase 1C fix: capture status code before potential dispose
        var statusCode = response.StatusCode;

        if (!response.IsSuccessStatusCode && statusCode != System.Net.HttpStatusCode.PartialContent)
        {
            response.Dispose();
            return StatusCode((int)statusCode, new { error = $"Remote returned {statusCode}" });
        }

        var contentType = response.Content.Headers.ContentType?.ToString() ?? "video/mp4";
        var contentRange = response.Content.Headers.ContentRange;
        var contentLength = response.Content.Headers.ContentLength;

        Response.Headers["Accept-Ranges"] = "bytes";

        // Remote returned a partial content response (standard range response)
        if (statusCode == System.Net.HttpStatusCode.PartialContent && contentRange is not null)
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
