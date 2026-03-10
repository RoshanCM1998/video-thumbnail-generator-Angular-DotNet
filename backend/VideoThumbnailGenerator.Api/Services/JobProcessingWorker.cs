namespace VideoThumbnailGenerator.Api.Services;

public class JobProcessingWorker : BackgroundService
{
    private readonly IBackgroundJobQueue _jobQueue;
    private readonly IJobStore _jobStore;
    private readonly IVideoProcessingService _processingService;
    private readonly ILogger<JobProcessingWorker> _logger;

    public JobProcessingWorker(
        IBackgroundJobQueue jobQueue,
        IJobStore jobStore,
        IVideoProcessingService processingService,
        ILogger<JobProcessingWorker> logger)
    {
        _jobQueue = jobQueue;
        _jobStore = jobStore;
        _processingService = processingService;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Job processing worker started");

        while (!stoppingToken.IsCancellationRequested)
        {
            string jobId;
            try
            {
                jobId = await _jobQueue.DequeueAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            var job = _jobStore.GetJob(jobId);
            if (job is null)
            {
                _logger.LogWarning("Dequeued job {JobId} but it was not found in store", jobId);
                continue;
            }

            try
            {
                await _processingService.ProcessJobAsync(job);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception processing job {JobId}", jobId);
                _jobStore.UpdateJob(jobId, j =>
                {
                    j.MarkError(ex.Message);
                });
            }
        }

        _logger.LogInformation("Job processing worker stopped");
    }
}
