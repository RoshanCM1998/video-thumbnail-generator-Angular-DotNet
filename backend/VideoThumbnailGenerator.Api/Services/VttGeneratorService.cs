using System.Text;

namespace VideoThumbnailGenerator.Api.Services;

public class VttGeneratorService
{
    private const int ThumbWidth = 160;
    private const int ThumbHeight = 90;
    private const int Columns = 10;

    public void GenerateVtt(string outputPath, string jobId, double duration, int interval)
    {
        var sb = new StringBuilder();
        sb.AppendLine("WEBVTT");
        sb.AppendLine();

        var thumbIndex = 0;
        for (double time = 0; time < duration; time += interval)
        {
            var endTime = Math.Min(time + interval, duration);
            var col = thumbIndex % Columns;
            var row = thumbIndex / Columns;
            var x = col * ThumbWidth;
            var y = row * ThumbHeight;

            sb.AppendLine($"{FormatTime(time)} --> {FormatTime(endTime)}");
            sb.AppendLine($"/api/thumbnails/{jobId}#xywh={x},{y},{ThumbWidth},{ThumbHeight}");
            sb.AppendLine();

            thumbIndex++;
            if (thumbIndex >= 100) break;
        }

        File.WriteAllText(outputPath, sb.ToString());
    }

    private static string FormatTime(double seconds)
    {
        var ts = TimeSpan.FromSeconds(seconds);
        return $"{(int)ts.TotalHours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2}.{ts.Milliseconds:D3}";
    }
}
