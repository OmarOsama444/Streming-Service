using System.Diagnostics;
using Newtonsoft.Json;

namespace Infrastructure.Services
{
    public static class FFprobe
    {
        public static async Task<MediaInfo> GetInfoAsync(
            string inputPath,
            CancellationToken cancellationToken)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = "ffprobe",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            startInfo.ArgumentList.Add("-v");
            startInfo.ArgumentList.Add("error");

            startInfo.ArgumentList.Add("-show_entries");
            startInfo.ArgumentList.Add(
                "stream=codec_type,width,height,r_frame_rate");

            startInfo.ArgumentList.Add(
                "-show_entries");

            startInfo.ArgumentList.Add(
                "format=duration");

            startInfo.ArgumentList.Add("-of");
            startInfo.ArgumentList.Add("json");

            startInfo.ArgumentList.Add(inputPath);

            using var process = new Process
            {
                StartInfo = startInfo
            };

            process.Start();

            var output =
                await process.StandardOutput.ReadToEndAsync(
                    cancellationToken);

            var error =
                await process.StandardError.ReadToEndAsync(
                    cancellationToken);

            await process.WaitForExitAsync(
                cancellationToken);

            if (process.ExitCode != 0)
            {
                throw new InvalidOperationException(
                    $"ffprobe failed: {error}");
            }

            // Deserialize JSON here
            // and return MediaInfo
            var response = JsonConvert.DeserializeObject<VideoMetadata>(output);
            var videoStream = response!.Streams.First(x => x.CodecType == "video");
            var audioStream = response!.Streams.FirstOrDefault(x => x.CodecType == "audio");
            var frameRateParts = videoStream.FrameRate.Split('/');
            return new MediaInfo(
                Width: videoStream.Width,
                Height: videoStream.Height,
                FrameRate: double.Parse(frameRateParts[0]) / double.Parse(frameRateParts[1]),
                Duration: double.Parse(response.Format.Duration),
                HasAudio: audioStream != null
            );
        }
    }
}