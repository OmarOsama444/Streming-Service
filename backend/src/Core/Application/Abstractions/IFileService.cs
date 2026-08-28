using Microsoft.AspNetCore.Http;

namespace Application.Abstractions;

public interface IFileService
{
    string ResolveUrl(string filePath);
    ICollection<string> ResolveUrls(ICollection<string> filePaths);
    public Task<string> UploadFileAsync(IFormFile file, Guid? overideFileId = null);
    Task<ICollection<string>> UploadFilesAsync(ICollection<IFormFile> files);
    public Task UploadDirectoryAsync(
     string directory,
     string prefix,
     CancellationToken cancellationToken = default);
    public Task RemoveFileAsync(string objectName);
    public Task DownloadFileAsync(
        string objectName,
        string destinationPath,
        CancellationToken cancellationToken = default);
}
