using MeetingProtocol.Core.Interfaces;
using System.Diagnostics;
using System.IO;

namespace MeetingProtocol.Infrastructure.Media;

public class FFmpegMediaProcessingService : IMediaProcessingService
{
    private static readonly string[] Allowed = { ".mp3", ".wav", ".m4a", ".mp4", ".mkv", ".mov", ".ogg", ".flac" };
    private readonly string _ffmpegPath;
    public FFmpegMediaProcessingService(string ffmpegPath = "ffmpeg") => _ffmpegPath = ffmpegPath;

    public async Task<string> ExtractAudioAsync(string sourcePath, string outputDir, CancellationToken ct)
    {
        if (!File.Exists(sourcePath)) throw new FileNotFoundException("Файл не найден", sourcePath);
        if (!Allowed.Contains(Path.GetExtension(sourcePath).ToLowerInvariant()))
            throw new NotSupportedException("Неподдерживаемый формат файла");

        Directory.CreateDirectory(outputDir);
        var output = Path.Combine(outputDir, "meeting.wav");

        var psi = new ProcessStartInfo(_ffmpegPath)
        {
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        foreach (var a in new[] { "-y", "-i", sourcePath, "-vn", "-ac", "1", "-ar", "16000", output })
            psi.ArgumentList.Add(a);

        using var p = Process.Start(psi) ?? throw new InvalidOperationException("Не удалось запустить FFmpeg");
        var err = await p.StandardError.ReadToEndAsync(ct);
        await p.WaitForExitAsync(ct);
        if (p.ExitCode != 0) throw new InvalidOperationException("FFmpeg завершился с ошибкой: " + err[^Math.Min(err.Length, 500)..]);
        return output;
    }
}