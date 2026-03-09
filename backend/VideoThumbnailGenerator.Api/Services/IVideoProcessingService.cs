using VideoThumbnailGenerator.Api.Models;

namespace VideoThumbnailGenerator.Api.Services;

public interface IVideoProcessingService
{
    Task ProcessJobAsync(Job job);
}
