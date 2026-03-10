using System.Threading.Channels;

namespace VideoThumbnailGenerator.Api.Services;

public class BackgroundJobQueue : IBackgroundJobQueue
{
    private readonly Channel<string> _channel = Channel.CreateBounded<string>(
        new BoundedChannelOptions(10)
        {
            FullMode = BoundedChannelFullMode.Wait
        });

    public void QueueJob(string jobId)
    {
        if (!_channel.Writer.TryWrite(jobId))
        {
            throw new InvalidOperationException("Job queue is full");
        }
    }

    public ValueTask<string> DequeueAsync(CancellationToken cancellationToken)
    {
        return _channel.Reader.ReadAsync(cancellationToken);
    }
}
