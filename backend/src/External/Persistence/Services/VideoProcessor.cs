using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Application.Abstractions;
using Application.Exceptions;
using Domain.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Minio;
using Newtonsoft.Json;
using Persistence.Options;

namespace Persistence.Services
{

    public static class FFmpegProcessor
    {
        private static string BuildFilter(
        IReadOnlyList<Rendition> renditions)
        {
            var splitOutputs = string.Join(
                "",
                Enumerable.Range(0, renditions.Count)
                    .Select(i => $"[v{i}]"));

            var scaleFilters = string.Join(
                ";",
                renditions.Select((rendition, i) =>
                    $"[v{i}]scale=-2:{rendition.Height}[v{i}out]"));

            return
                $"[0:v]split={renditions.Count}{splitOutputs};" +
                scaleFilters;
        }
        public static async Task GenerateHlsAsync(
            string inputPath,
            string outputDirectory,
            IReadOnlyList<Rendition> renditions,
            CancellationToken cancellationToken)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = "ffmpeg",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            startInfo.ArgumentList.Add("-i");
            startInfo.ArgumentList.Add(inputPath);

            // Build filter_complex
            var filter = BuildFilter(renditions);

            startInfo.ArgumentList.Add("-filter_complex");
            startInfo.ArgumentList.Add(filter);

            // Add maps / encoding settings
            // ...

            using var process = new Process
            {
                StartInfo = startInfo
            };

            process.Start();

            var stderrTask =
                process.StandardError.ReadToEndAsync(
                    cancellationToken);

            await process.WaitForExitAsync(
                cancellationToken);

            var stderr = await stderrTask;

            if (process.ExitCode != 0)
            {
                throw new InvalidOperationException(
                    $"FFmpeg failed: {stderr}");
            }
        }
    }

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

            startInfo.ArgumentList.Add("-select_streams");
            startInfo.ArgumentList.Add("v:0");

            startInfo.ArgumentList.Add("-show_entries");
            startInfo.ArgumentList.Add(
                "stream=width,height,r_frame_rate");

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
            var stream = response!.Streams.First();
            var frameRateParts = stream.FrameRate.Split('/');
            return new MediaInfo(
                Width: stream.Width,
                Height: stream.Height,
                FrameRate: double.Parse(frameRateParts[0]) / double.Parse(frameRateParts[1]),
                Duration: double.Parse(response.Format.Duration)
            );
        }
    }
    public sealed class VideoProcessor(
        IGenericRepository<Video, Guid> videoRepo,
        IUnitOfWork unitOfWork,
        IFileService fileService,
        IOptions<MinioSettings> settings,
        ILogger<VideoProcessor> logger
    )
    {
        public async Task ProcessAsync(
            Guid videoId,
            CancellationToken cancellationToken = default)
        {
            // 6. Mark video as ready
            var video = await videoRepo.GetById(videoId) ?? throw new NotFoundException("Video.NotFound");

            var workingDirectory = Path.Combine(
                Path.GetTempPath(),
                settings.Value.Bucket,
                video.Id.ToString());
            try
            {
                Directory.CreateDirectory(workingDirectory);

                var inputPath = Path.Combine(
                    workingDirectory,
                    video.ObjectName);

                var outputDirectory = Path.Combine(
                    workingDirectory,
                    "hls");

                Directory.CreateDirectory(outputDirectory);

                // 1. Download original video
                await fileService.DownloadFileAsync(
                    video.ObjectName,
                    inputPath,
                    cancellationToken);

                // 2. Inspect video
                var mediaInfo = await FFprobe.GetInfoAsync(
                    inputPath,
                    cancellationToken);

                // 3. Choose qualities
                var renditions = RenditionSelector
                    .Select(mediaInfo);

                // 4. Run FFmpeg
                await FFmpegProcessor.GenerateHlsAsync(
                    inputPath,
                    outputDirectory,
                    renditions,
                    cancellationToken);

                // // 5. Upload generated HLS files
                await fileService.UploadDirectoryAsync(
                    outputDirectory,
                    $"{settings.Value.Bucket}/{videoId}/hls",
                    cancellationToken);


                if (video is not null)
                {
                    video.Processed = true;
                    video.HlsPath =
                        $"{settings.Value.Bucket}/{videoId}/hls/master.m3u8";
                    video.Duration = mediaInfo.Duration;

                    await unitOfWork.SaveChangesAsync(
                        cancellationToken);
                }

                logger.LogInformation(
                    "Finished processing video {VideoId}",
                    videoId);
            }
            catch (Exception ex)
            {
                logger.LogError("{message}", ex.Message);
                throw;
            }
            finally
            {
                // Delete temporary files
                if (Directory.Exists(workingDirectory))
                {
                    Directory.Delete(
                        workingDirectory,
                        recursive: true);
                }
            }
        }
    }
}