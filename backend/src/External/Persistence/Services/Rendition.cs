namespace Persistence.Services
{
    public sealed record Rendition(
    string Name,
    int Height,
    int VideoBitrate,
    int AudioBitrate);
}