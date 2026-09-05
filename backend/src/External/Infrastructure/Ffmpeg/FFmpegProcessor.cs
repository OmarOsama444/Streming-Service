using System.Diagnostics;

namespace Infrastructure.Services
{
    public static class FFmpegProcessor
    {
        private static string BuildFilter(
        IReadOnlyList<Rendition> renditions)
        {
            var splitOutputs = string.Join(
                "",
                Enumerable.Range(0, renditions.Count)
                    .Select(i => $"[v{i}]"));

            var scaleFilters = string.Join(
                ";",
                renditions.Select((rendition, i) =>
                    $"[v{i}]scale=-2:{rendition.Height}[v{i}out]"));

            return
                $"[0:v]split={renditions.Count}{splitOutputs};" +
                scaleFilters;
        }
        public static async Task GenerateHlsAsync(
            string workingDirectory,
            string objectName,
            bool hasAudio,
            IReadOnlyList<Rendition> renditions,
            CancellationToken cancellationToken)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = "ffmpeg",
                WorkingDirectory = workingDirectory,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            startInfo.ArgumentList.Add("-i");
            startInfo.ArgumentList.Add(objectName);

            // Build filter_complex
            var filter = BuildFilter(renditions);

            startInfo.ArgumentList.Add("-filter_complex");
            startInfo.ArgumentList.Add(filter);

            for (var i = 0; i < renditions.Count; i++)
            {
                startInfo.ArgumentList.Add("-map");
                startInfo.ArgumentList.Add($"[v{i}out]");

                if (hasAudio)
                {
                    startInfo.ArgumentList.Add("-map");
                    startInfo.ArgumentList.Add("0:a:0?");
                }
            }

            // H.264 video
            startInfo.ArgumentList.Add("-c:v");
            startInfo.ArgumentList.Add("libx264");

            // AAC audio
            startInfo.ArgumentList.Add("-c:a");
            startInfo.ArgumentList.Add("aac");

            // Video bitrate and audio bitrate for each rendition
            for (var i = 0; i < renditions.Count; i++)
            {
                startInfo.ArgumentList.Add($"-b:v:{i}");
                startInfo.ArgumentList.Add(
                    $"{renditions[i].VideoBitrate}k");

                if (hasAudio)
                {
                    startInfo.ArgumentList.Add($"-b:a:{i}");
                    startInfo.ArgumentList.Add(
                        $"{renditions[i].AudioBitrate}k");
                }
            }

            // GOP / keyframe settings.
            // 180 = 6 seconds at 30 FPS.
            startInfo.ArgumentList.Add("-g");
            startInfo.ArgumentList.Add("180");

            startInfo.ArgumentList.Add("-keyint_min");
            startInfo.ArgumentList.Add("180");

            startInfo.ArgumentList.Add("-sc_threshold");
            startInfo.ArgumentList.Add("0");

            // HLS output
            startInfo.ArgumentList.Add("-f");
            startInfo.ArgumentList.Add("hls");

            startInfo.ArgumentList.Add("-hls_time");
            startInfo.ArgumentList.Add("6");

            startInfo.ArgumentList.Add("-hls_playlist_type");
            startInfo.ArgumentList.Add("vod");

            // fMP4 segments
            startInfo.ArgumentList.Add("-hls_segment_type");
            startInfo.ArgumentList.Add("fmp4");

            startInfo.ArgumentList.Add("-hls_flags");
            startInfo.ArgumentList.Add("independent_segments");

            var streamMap =
                hasAudio ? string.Join(
                " ",
                renditions.Select(
                    (_, i) =>
                        $"v:{i},a:{i},name:{renditions[i].Name}"))
                        : string.Join(
                " ",
                renditions.Select(
                    (_, i) =>
                        $"v:{i},name:{renditions[i].Name}"));

            startInfo.ArgumentList.Add("-var_stream_map");
            startInfo.ArgumentList.Add(streamMap);

            // Master playlist
            startInfo.ArgumentList.Add("-master_pl_name");
            startInfo.ArgumentList.Add("master.m3u8");

            // Segment filenames
            startInfo.ArgumentList.Add("-hls_segment_filename");
            startInfo.ArgumentList.Add("hls/%v/segment%03d.m4s");

            // Individual playlists
            startInfo.ArgumentList.Add("hls/%v/playlist.m3u8");
            using var process = new Process
            {
                StartInfo = startInfo
            };

            process.Start();

            var errorTask =
                process.StandardError.ReadToEndAsync(
                    cancellationToken);

            var outputTask =
                process.StandardOutput.ReadToEndAsync(
                    cancellationToken);

            await process.WaitForExitAsync(
                cancellationToken);

            var error = await errorTask;
            var output = await outputTask;

            if (process.ExitCode != 0)
            {
                throw new InvalidOperationException(
                    $"FFmpeg failed with exit code " +
                    $"{process.ExitCode}:{Environment.NewLine}{error}");
            }
        }
    }
}