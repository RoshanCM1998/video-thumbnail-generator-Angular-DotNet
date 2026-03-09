using System.Diagnostics;
using System.Globalization;
using VideoThumbnailGenerator.Api.Models;

namespace VideoThumbnailGenerator.Api.Services;

public class VideoProcessingService : IVideoProcessingService
{
    private readonly IJobStore _jobStore;
    private readonly VttGeneratorService _vttGenerator;
    private readonly ILogger<VideoProcessingService> _logger;

    public VideoProcessingService(IJobStore jobStore, VttGeneratorService vttGenerator, ILogger<VideoProcessingService> logger)
    {
        _jobStore = jobStore;
        _vttGenerator = vttGenerator;
        _logger = logger;
    }

    public async Task ProcessJobAsync(Job job)
    {
        try
        {
            _jobStore.UpdateJob(job.Id, j => j.Status = "processing");

            var inputPath = job.VideoPath!;
            var duration = await GetDurationAsync(inputPath);

            _jobStore.UpdateJob(job.Id, j => j.Duration = duration);

            var interval = (int)Math.Max(2, Math.Min(60, Math.Ceiling(duration / 100.0)));
            _jobStore.UpdateJob(job.Id, j => j.Interval = interval);

            var spritePath = Path.Combine(job.OutputDir!, "sprite.jpg");
            await GenerateSpriteAsync(inputPath, spritePath, interval);

            var vttPath = Path.Combine(job.OutputDir!, "thumbs.vtt");
            _vttGenerator.GenerateVtt(vttPath, job.Id, duration, interval);

            _jobStore.UpdateJob(job.Id, j =>
            {
                j.SpritePath = spritePath;
                j.VttPath = vttPath;
                j.Status = "done";
            });

            _logger.LogInformation("Job {JobId} completed successfully", job.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Job {JobId} failed", job.Id);
            _jobStore.UpdateJob(job.Id, j =>
            {
                j.Status = "error";
                j.Error = ex.Message;
            });
        }
    }

    private async Task<double> GetDurationAsync(string inputPath)
    {
        var args = $"-v error -show_entries format=duration -of csv=p=0 \"{inputPath}\"";
        var output = await RunProcessAsync("ffprobe", args);
        var trimmed = output.Trim();

        if (!double.TryParse(trimmed, CultureInfo.InvariantCulture, out var duration) || duration <= 0)
        {
            throw new InvalidOperationException($"Could not determine video duration. ffprobe output: '{trimmed}'");
        }

        _logger.LogInformation("Video duration: {Duration}s", duration);
        return duration;
    }

    private async Task GenerateSpriteAsync(string inputPath, string outputPath, int interval)
    {
        var args = $"-i \"{inputPath}\" -vf \"fps=1/{interval},scale=160:90,tile=10x10\" -frames:v 1 -y \"{outputPath}\"";
        await RunProcessAsync("ffmpeg", args);

        if (!File.Exists(outputPath))
        {
            throw new InvalidOperationException("FFmpeg did not produce a sprite sheet");
        }

        _logger.LogInformation("Sprite sheet generated at {Path}", outputPath);
    }

    private static async Task<string> RunProcessAsync(string fileName, string arguments)
    {
        var psi = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = Process.Start(psi)
            ?? throw new InvalidOperationException($"Failed to start {fileName}");

        // Read stdout and stderr concurrently to avoid deadlock.
        // FFmpeg writes heavily to stderr (progress info), which fills the pipe buffer.
        // If we read sequentially, the process blocks on stderr write while we wait on stdout.
        var stdoutTask = process.StandardOutput.ReadToEndAsync();
        var stderrTask = process.StandardError.ReadToEndAsync();

        await Task.WhenAll(stdoutTask, stderrTask);
        await process.WaitForExitAsync();

        var stdout = stdoutTask.Result;
        var stderr = stderrTask.Result;

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"{fileName} exited with code {process.ExitCode}: {stderr}");
        }

        return stdout;
    }
}
