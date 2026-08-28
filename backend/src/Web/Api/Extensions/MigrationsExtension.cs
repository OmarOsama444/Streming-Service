using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Minio;
using Minio.DataModel.Args;
using Persistence.Data;
using Persistence.Options;

namespace Api.Extensions;

public static class MigrationsExtension
{
    public async static Task AddMigrations(this IApplicationBuilder application)
    {
        using var scope = application.ApplicationServices.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var migrationOptions = scope.ServiceProvider.GetRequiredService<IOptions<MigrationOptions>>().Value;

        if (migrationOptions.DatabaseOnStartup)
        {
            dbContext.Database.Migrate();
        }

        if (migrationOptions.MinioOnStartup)
        {
            var minioClient = scope.ServiceProvider.GetRequiredService<IMinioClient>();
            await CreateBucketWithPoliciesAsync(minioClient, "videos");
        }
    }
    public static async Task CreateBucketWithPoliciesAsync(IMinioClient _minio, string bucketName)
    {
        bool exists = await _minio.BucketExistsAsync(
            new BucketExistsArgs().WithBucket(bucketName));

        if (!exists)
        {
            await _minio.MakeBucketAsync(
                new MakeBucketArgs().WithBucket(bucketName));

            var policyJson = GeneratePolicy(bucketName);
            await _minio.SetPolicyAsync(
                new SetPolicyArgs()
                    .WithBucket(bucketName)
                    .WithPolicy(policyJson));
        }
    }

    private static string GeneratePolicy(string bucketName)
    {
        var policy = new
        {
            Version = "2012-10-17",
            Statement = new[]
            {
                new
                {
                    Effect = "Allow",
                    Principal = new { AWS = "*" },
                    Action = new[] { "s3:GetObject" },
                    Resource = new[]
                    {
                        $"arn:aws:s3:::{bucketName}/*"
                    }
                }
            }
        };

        return JsonSerializer.Serialize(policy);
    }
}
