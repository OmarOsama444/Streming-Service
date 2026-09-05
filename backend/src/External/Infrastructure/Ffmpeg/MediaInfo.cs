using System.Text.Json.Serialization;
using Newtonsoft.Json;

namespace Infrastructure.Services
{
    public sealed record MediaInfo(
    int Width,
    int Height,
    double FrameRate,
    double Duration,
    bool HasAudio);
    public class VideoMetadata
    {
        public List<StreamMetadata> Streams { get; set; } = [];
        public FormatMetadata Format { get; set; } = new();
    }

    public class StreamMetadata
    {
        [JsonProperty("codec_type")]
        public string CodecType { get; set; } = string.Empty;
        [JsonProperty("width")]
        public int Width { get; set; }
        [JsonProperty("height")]
        public int Height { get; set; }
        [JsonProperty("r_frame_rate")]
        public string FrameRate { get; set; } = string.Empty;
    }

    public class FormatMetadata
    {
        public string Duration { get; set; } = string.Empty;
    }
}