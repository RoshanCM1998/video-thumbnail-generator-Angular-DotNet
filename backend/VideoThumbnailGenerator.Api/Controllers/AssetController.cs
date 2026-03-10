using Microsoft.AspNetCore.Mvc;
using VideoThumbnailGenerator.Api.Services;

namespace VideoThumbnailGenerator.Api.Controllers;

[ApiController]
[Route("api")]
public class AssetController : ControllerBase
{
    private readonly IJobStore _jobStore;

    public AssetController(IJobStore jobStore)
    {
        _jobStore = jobStore;
    }

    [HttpGet("thumbnails/{jobId}")]
    [HttpHead("thumbnails/{jobId}")]
    [ResponseCache(Duration = 86400)]
    public IActionResult GetThumbnails(string jobId)
    {
        var job = _jobStore.GetJob(jobId);
        if (job is null) return NotFound();
        if (job.SpritePath is null || !System.IO.File.Exists(job.SpritePath)) return NotFound();

        return PhysicalFile(job.SpritePath, "image/jpeg", enableRangeProcessing: true);
    }

    [HttpGet("vtt/{jobId}")]
    [HttpHead("vtt/{jobId}")]
    [ResponseCache(Duration = 86400)]
    public IActionResult GetVtt(string jobId)
    {
        var job = _jobStore.GetJob(jobId);
        if (job is null) return NotFound();
        if (job.VttPath is null || !System.IO.File.Exists(job.VttPath)) return NotFound();

        return PhysicalFile(job.VttPath, "text/vtt");
    }
}
