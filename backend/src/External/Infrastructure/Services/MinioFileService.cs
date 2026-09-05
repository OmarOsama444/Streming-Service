using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Minio;
using Minio.DataModel.Args;
using Infrastructure.Options;
using Application.Abstractions;

namespace Infrastructure.Services;



public class MinioFileService(
    IMinioClient minio,
    IOptions<MinioSettings> options) : IFileService

{
    private readonly IMinioClient _minio = minio;
    private readonly MinioSettings _minioSettings = options.Value;

    public async Task RemoveFileAsync(string objectName)
    {
        await _minio.RemoveObjectAsync(
            new RemoveObjectArgs()
                .WithBucket(_minioSettings.Bucket)
                .WithObject(objectName));
    }


    public string ResolveUrl(string filePath)
    {
        return $"http://{_minioSettings.PublicEndpoint}/{_minioSettings.Bucket}/{filePath}";
    }
    public ICollection<string> ResolveUrls(ICollection<string> filePaths)
    {
        ICollection<string> urls = [];
        foreach (var filePath in filePaths)
        {
            urls.Add(ResolveUrl(filePath));
        }
        return urls;
    }
    public async Task<string> UploadFileAsync(IFormFile file, Guid? overideFileId = null)
    {
        string objectName = $"{overideFileId ?? Guid.NewGuid()}{Path.GetExtension(file.FileName)}";

        using var stream = file.OpenReadStream();

        await _minio.PutObjectAsync(new PutObjectArgs()
            .WithBucket(_minioSettings.Bucket)
            .WithObject(objectName)
            .WithStreamData(stream)
            .WithObjectSize(stream.Length)
            .WithContentType(file.ContentType));

        return objectName;
    }

    public async Task<ICollection<string>> UploadFilesAsync(ICollection<IFormFile> files)
    {
        ICollection<string> filePaths = [];
        foreach (var file in files)
        {
            filePaths.Add(await UploadFileAsync(file));
        }
        return filePaths;
    }

    public async Task DownloadFileAsync(
        string objectName,
        string destinationPath,
        CancellationToken cancellationToken = default)
    {
        var directory = Path.GetDirectoryName(destinationPath);

        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await _minio.GetObjectAsync(
            new GetObjectArgs()
                .WithBucket(_minioSettings.Bucket)
                .WithObject(objectName)
                .WithFile(destinationPath),
            cancellationToken);
    }

    public async Task UploadDirectoryAsync(
     string directory,
     string prefix,
     CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(directory))
        {
            throw new DirectoryNotFoundException(directory);
        }

        foreach (var file in Directory.EnumerateFiles(
            directory,
            "*",
            SearchOption.AllDirectories))
        {
            cancellationToken.ThrowIfCancellationRequested();

            var relativePath = Path.GetRelativePath(
                directory,
                file);

            // Windows uses '\', but MinIO object names
            // should use '/'.
            relativePath = relativePath.Replace(
                Path.DirectorySeparatorChar,
                '/');

            var objectName =
                $"{prefix.TrimEnd('/')}/{relativePath}";

            var contentType = GetContentType(file);

            await using var stream =
                File.OpenRead(file);

            await _minio.PutObjectAsync(
                new PutObjectArgs()
                    .WithBucket(_minioSettings.Bucket)
                    .WithObject(objectName)
                    .WithStreamData(stream)
                    .WithObjectSize(stream.Length)
                    .WithContentType(contentType),
                cancellationToken);
        }


    }

    private static string GetContentType(string filePath)
    {
        return Path.GetExtension(filePath)
            .ToLowerInvariant() switch
        {
            ".m3u8" => "application/vnd.apple.mpegurl",
            ".m4s" => "video/iso.segment",
            ".mp4" => "video/mp4",
            ".ts" => "video/mp2t",
            ".mp3" => "audio/mpeg",
            ".aac" => "audio/aac",
            ".jpg" => "image/jpeg",
            ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            ".pdf" => "application/pdf",
            _ => "application/octet-stream"
        };
    }
}