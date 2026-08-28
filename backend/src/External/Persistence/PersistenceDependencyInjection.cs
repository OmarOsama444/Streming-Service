using Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Quartz;
using Application.Abstractions;
using Domain.Abstractions;
using Persistence.Outbox;
using Persistence.Repositories;
using Persistence.Options;
using Minio;
using Microsoft.Extensions.Options;
using Persistence.Services;

namespace Persistence;

public static class PersistenceDependencyInjection
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        string dbConnectionString = configuration.GetConnectionString("RommieDb")!;
        services.AddDbContext<AppDbContext>((sp, options) =>
        {
            options
                .UseNpgsql(dbConnectionString, op => op.MigrationsAssembly(AssemblyRefrence.Assembly))
                .UseSnakeCaseNamingConvention()
                .AddInterceptors(sp.GetRequiredService<PublishOutboxMessagesInterceptor>());
        });
        services.ConfigureOptions<ConfigureProcessOutboxJob>();
        services
            .AddOptions<OutBoxOptions>()
            .Bind(configuration.GetSection("OutBox"));
        services
            .AddOptions<MigrationOptions>()
            .Bind(configuration.GetSection("Migration"));
        // services.Decorate(typeof(IDomainEventHandler<>), typeof(OutboxIdempotentDomainEventHandlerDecorator<>));
        services.TryAddSingleton<PublishOutboxMessagesInterceptor>();
        services.Configure<MinioSettings>(configuration.GetSection("Minio"));
        services.AddSingleton<IMinioClient>(sp =>
        {
            MinioSettings settings = sp.GetRequiredService<IOptions<MinioSettings>>().Value;
            return new MinioClient()
                .WithEndpoint(settings.Endpoint)
                .WithCredentials(settings.AccessKey, settings.SecretKey)
                .WithSSL(settings.UseSSL)
                .Build();
        });
        services.AddScoped<IFileService, MinioFileService>();
        services.AddScoped<IUnitOfWork>(x => x.GetRequiredService<AppDbContext>());
        services.AddScoped<VideoService>();
        services.AddScoped<VideoProcessor>();
        services.AddScoped<IDbConnectionFactory>(x => new DbConnectionFactory(dbConnectionString));
        services.AddScoped(typeof(IGenericRepository<,>), typeof(GenericRepository<,>));
        // adding quartz for background jobs 
        services.AddQuartz();
        services.AddQuartzHostedService(options => options.WaitForJobsToComplete = true);
        return services;
    }
}
