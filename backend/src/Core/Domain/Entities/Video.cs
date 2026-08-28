using Domain.Abstractions;

namespace Domain.Entities;

public class Video : Entity
{
    public Guid Id { get; set; }
    public string ObjectName { get; set; } = string.Empty;
    public bool Processed { get; set; } = false;
    public string Title { get; set; } = string.Empty;
    public string HlsPath { get; set; } = string.Empty;
    public double Duration { get; set; } = 0;
    public string Description { get; set; } = string.Empty;
    public static Video Create(string title, string description)
    {
        return new Video
        {
            Id = Guid.NewGuid(),
            Title = title,
            Description = description,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow,
            Processed = false
        };
    }
}