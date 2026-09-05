using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.EntityConfigs;

public class VideoEntityConfig : IEntityTypeConfiguration<Video>
{
    public void Configure(EntityTypeBuilder<Video> builder)
    {
        builder.HasIndex(x => x.CreatedAtUtc);
        builder.HasIndex(x => x.UpdatedAtUtc);
        builder.HasIndex(x => x.Title).IsUnique();
        builder.HasIndex(x => x.Processed);
        builder.HasKey(x => x.Id);
    }
}
