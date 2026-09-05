namespace Infrastructure.Services
{
    public static class RenditionSelector
    {
        private static readonly Rendition[] Available =
        [
            new("1080p", 1080, 5000, 128),
            new("720p",   720, 2500, 128),
            new("480p",   480, 1200, 128),
            new("360p",   360,  700,  96),
            new("240p",   240,  400,  64)
        ];

        public static (bool, IReadOnlyList<Rendition>) Select(
            MediaInfo media)
        {
            return (media.HasAudio, Available
                .Where(x => x.Height <= media.Height)
                .ToList());
        }
    }
}