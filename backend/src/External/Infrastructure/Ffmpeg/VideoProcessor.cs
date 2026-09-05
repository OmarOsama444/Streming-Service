using Application.Abstractions;
using Application.Exceptions;
using Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services
{
    public sealed class VideoProcessor(
        IGenericRepository<Video, Guid> videoRepo,
        IUnitOfWork unitOfWork,
        IFileService fileService,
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
                "segments",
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
                var (hasAudio, renditions) = RenditionSelector
                    .Select(mediaInfo);

                // 4. Run FFmpeg
                await FFmpegProcessor.GenerateHlsAsync(
                    workingDirectory,
                    video.ObjectName,
                    hasAudio,
                    renditions,
                    cancellationToken);

                // // 5. Upload generated HLS files
                await fileService.UploadDirectoryAsync(
                    outputDirectory,
                    $"segments/{videoId}/hls",
                    cancellationToken);


                if (video is not null)
                {
                    video.Processed = true;
                    video.HlsPath =
                        $"segments/{videoId}/hls/master.m3u8";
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