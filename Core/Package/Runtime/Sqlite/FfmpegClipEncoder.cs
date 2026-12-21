#nullable enable

using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;

namespace Musicmania.Sqlite
{
    /// <summary>
    ///     Creates an independent MP3 excerpt using the installed desktop FFmpeg executable.
    /// </summary>
    internal static class FfmpegClipEncoder
    {
        /// <summary>
        ///     Writes a compressed excerpt from the source audio to the staging file.
        /// </summary>
        /// <param name="ffmpegExecutable">The encoder executable.</param>
        /// <param name="audioPath">The original audio file.</param>
        /// <param name="start">The offset where the excerpt begins.</param>
        /// <param name="duration">The maximum length of the excerpt.</param>
        /// <param name="scratch">The staging file for the output.</param>
        /// <param name="token">The token that cancels encoding.</param>
        public static void Encode(string ffmpegExecutable, string audioPath, TimeSpan start, TimeSpan duration,
            string scratch, CancellationToken token)
        {
            var configuration = new ProcessStartInfo(ffmpegExecutable)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true,
            };
            foreach (var argument in new[]
            {
                "-nostdin", "-v", "error", "-ss", start.TotalSeconds.ToString(CultureInfo.InvariantCulture),
                "-i", Path.GetFullPath(audioPath), "-t", duration.TotalSeconds.ToString(CultureInfo.InvariantCulture),
                "-map", "0:a:0", "-vn", "-c:a", "libmp3lame", "-b:a", "128k", "-map_metadata", "-1", "-f", "mp3", scratch,
            })
            {
                configuration.ArgumentList.Add(argument);
            }

            using var process = Process.Start(configuration) ?? throw new IOException("FFmpeg could not be started.");
            var errors = process.StandardError.ReadToEndAsync();
            using var cancellation = token.Register(() =>
            {
                try
                {
                    if (!process.HasExited)
                    {
                        process.Kill();
                    }
                }
                catch (InvalidOperationException)
                {
                }
            });
            process.WaitForExit();
            _ = errors.GetAwaiter().GetResult();
            token.ThrowIfCancellationRequested();
            if (process.ExitCode != 0 || !File.Exists(scratch))
            {
                throw new InvalidDataException("FFmpeg could not create the selected audio excerpt.");
            }
        }
    }
}
