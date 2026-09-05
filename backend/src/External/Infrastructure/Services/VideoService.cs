using Application.Abstractions;
using Domain.Entities;
using Microsoft.AspNetCore.Http;

namespace Infrastructure.Services;

public class VideoService(
    IGenericRepository<Video, Guid> videoRepo,
    IUnitOfWork unitOfWork,
    IFileService fileService)
{
    public async Task<Video> UploadVideo(IFormFile file, CancellationToken cancellationToken)
    {
        var video = Video.Create(
            Guid.NewGuid().ToString(),
            ""
        );
        videoRepo.Add(video);
        var objectName = await fileService.UploadFileAsync(file, video.Id);
        video.ObjectName = objectName;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return video;
    }
}
