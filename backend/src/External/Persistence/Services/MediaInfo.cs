using System.Text.Json.Serialization;
using Newtonsoft.Json;

namespace Persistence.Services
{
    public sealed record MediaInfo(
    int Width,
    int Height,
    double FrameRate,
    double Duration);
    public class VideoMetadata
    {
        public List<StreamMetadata> Streams { get; set; } = [];
        public FormatMetadata Format { get; set; } = new();
    }

    public class StreamMetadata
    {
        public int Width { get; set; }
        public int Height { get; set; }
        [JsonProperty("r_frame_rate")]
        public string FrameRate { get; set; } = string.Empty;
    }

    public class FormatMetadata
    {
        public string Duration { get; set; } = string.Empty;
    }
}