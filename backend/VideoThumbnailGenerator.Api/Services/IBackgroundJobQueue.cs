namespace VideoThumbnailGenerator.Api.Services;

public interface IBackgroundJobQueue
{
    void QueueJob(string jobId);
    ValueTask<string> DequeueAsync(CancellationToken cancellationToken);
}
