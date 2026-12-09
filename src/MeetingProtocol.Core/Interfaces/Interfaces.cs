using MeetingProtocol.Core.Domain;
using MeetingProtocol.Core.Models;

namespace MeetingProtocol.Core.Interfaces;

public interface IMediaProcessingService
{
    /// <summary>Проверяет доступность FFmpeg.</summary>
    bool IsAvailable();
    Task<string> ExtractAudioAsync(string sourcePath, string outputDir, CancellationToken ct);
}

public interface ISpeechRecognitionService
{
    /// <summary>Проверяет наличие файла ggml-модели на диске.</summary>
    bool IsModelAvailable();
    Task<List<TranscriptSegment>> TranscribeAsync(string wavPath, string language, CancellationToken ct);
}

public interface ILlmProtocolService
{
    /// <summary>Проверяет доступность LLM-сервера перед началом обработки.</summary>
    Task EnsureAvailableAsync(CancellationToken ct);
    Task<ChunkAnalysis> AnalyzeChunkAsync(TranscriptChunk chunk, CancellationToken ct);
    Task<string> SummarizeAsync(IReadOnlyList<TopicDto> topics, IReadOnlyList<string> decisions, CancellationToken ct);
}

public interface IMeetingRepository
{
    Task AddAsync(Meeting meeting, CancellationToken ct);
    Task<Meeting?> GetAsync(Guid id, CancellationToken ct);
    Task<List<Meeting>> ListAsync(CancellationToken ct);
    Task SaveAsync(Meeting meeting, CancellationToken ct);
    Task LogAsync(Guid meetingId, string stage, string status, string? message, CancellationToken ct);
}