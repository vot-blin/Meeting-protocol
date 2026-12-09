using MeetingProtocol.Core.Domain;
using MeetingProtocol.Core.Interfaces;
using System.IO;
using Whisper.net;

namespace MeetingProtocol.Infrastructure.SpeechRecognition;

public class WhisperSpeechRecognitionService : ISpeechRecognitionService
{
    private readonly string _modelPath;
    public WhisperSpeechRecognitionService(string modelPath) => _modelPath = modelPath;

    public bool IsModelAvailable() => File.Exists(_modelPath);

    public async Task<List<TranscriptSegment>> TranscribeAsync(string wavPath, string language, CancellationToken ct)
    {
        if (!File.Exists(_modelPath)) throw new FileNotFoundException("Модель Whisper не найдена", _modelPath);

        using var factory = WhisperFactory.FromPath(_modelPath);
        using var processor = factory.CreateBuilder().WithLanguage(language).Build();
        using var stream = File.OpenRead(wavPath);

        var result = new List<TranscriptSegment>();
        int i = 0;
        await foreach (var seg in processor.ProcessAsync(stream, ct))
        {
            result.Add(new TranscriptSegment
            {
                SegmentIndex = i++,
                StartTime = seg.Start.TotalSeconds,
                EndTime = seg.End.TotalSeconds,
                Text = seg.Text.Trim()
            });
        }
        return result;
    }
}