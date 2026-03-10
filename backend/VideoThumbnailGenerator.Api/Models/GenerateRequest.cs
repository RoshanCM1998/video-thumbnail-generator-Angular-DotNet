using System.ComponentModel.DataAnnotations;

namespace VideoThumbnailGenerator.Api.Models;

public class GenerateRequest
{
    [Required]
    [Url]
    [StringLength(2048)]
    public string? Url { get; set; }
}
