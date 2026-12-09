using System.IO;
using MeetingProtocol.Core.Domain;
using MeetingProtocol.Core.Interfaces;
using MeetingProtocol.Core.Models;

namespace MeetingProtocol.Core.Application;

public class MeetingProcessingService
{
    private readonly IMeetingRepository _repo;
    private readonly IMediaProcessingService _media;
    private readonly ISpeechRecognitionService _asr;
    private readonly ILlmProtocolService _llm;
    private readonly TranscriptChunker _chunker = new();
    private readonly string _storageRoot;

    public MeetingProcessingService(IMeetingRepository repo, IMediaProcessingService media,
        ISpeechRecognitionService asr, ILlmProtocolService llm, string storageRoot)
        => (_repo, _media, _asr, _llm, _storageRoot) = (repo, media, asr, llm, storageRoot);

    public async Task<Meeting> ProcessAsync(string filePath, string title,
        IProgress<string> progress, CancellationToken ct)
    {
        var meeting = new Meeting { Title = string.IsNullOrWhiteSpace(title) ? "Новая встреча" : title, SourceFilePath = filePath };

        // Предварительная проверка внешних зависимостей (модель Whisper, Ollama)
        if (!_media.IsAvailable())
            throw new InvalidOperationException("FFmpeg не найден. Установите FFmpeg и укажите путь в appsettings.json.");
        if (!_asr.IsModelAvailable())
            throw new FileNotFoundException("Модель Whisper не найдена. Скачайте ggml-модель и укажите путь в appsettings.json.");
        await _llm.EnsureAvailableAsync(ct);

        await _repo.AddAsync(meeting, ct);
        try
        {
            progress.Report("Извлечение аудио...");
            var dir = Path.Combine(_storageRoot, "audio", meeting.Id.ToString());
            meeting.AudioFilePath = await _media.ExtractAudioAsync(filePath, dir, ct);
            meeting.Status = MeetingStatus.AudioExtracted;
            await _repo.SaveAsync(meeting, ct);
            await _repo.LogAsync(meeting.Id, "Audio", "OK", null, ct);

            progress.Report("Распознавание речи...");
            var segments = await _asr.TranscribeAsync(meeting.AudioFilePath, meeting.Language, ct);
            segments.ForEach(s => s.MeetingId = meeting.Id);
            meeting.Segments = segments;
            meeting.Status = MeetingStatus.Transcribed;
            await _repo.SaveAsync(meeting, ct);
            await _repo.LogAsync(meeting.Id, "ASR", "OK", $"Сегментов: {segments.Count}", ct);

            var chunks = _chunker.Split(segments);
            foreach (var chunk in chunks)
            {
                progress.Report($"Анализ LLM: фрагмент {chunk.Index + 1}/{chunks.Count}");
                var r = await _llm.AnalyzeChunkAsync(chunk, ct);
                foreach (var t in r.Topics)
                    meeting.Topics.Add(new ProtocolTopic
                    {
                        MeetingId = meeting.Id,
                        Title = t.Title,
                        Description = t.Description,
                        StartTime = chunk.Start,
                        EndTime = chunk.End
                    });
                foreach (var d in r.Decisions)
                    meeting.Decisions.Add(new ProtocolDecision
                    {
                        MeetingId = meeting.Id,
                        Content = d,
                        SourceStartTime = chunk.Start,
                        SourceEndTime = chunk.End
                    });
                foreach (var a in r.ActionItems)
                    meeting.ActionItems.Add(new ActionItem
                    {
                        MeetingId = meeting.Id,
                        Description = a.Description,
                        Assignee = a.Assignee,
                        DueDate = a.DueDate,
                        Priority = a.Priority,
                        SourceStartTime = chunk.Start,
                        SourceEndTime = chunk.End
                    });
            }

            Deduplicate(meeting);
            progress.Report("Формирование резюме...");
            meeting.Summary = await _llm.SummarizeAsync(
                meeting.Topics.Select(t => new TopicDto { Title = t.Title, Description = t.Description }).ToList(),
                meeting.Decisions.Select(d => d.Content).ToList(), ct);
            meeting.Status = MeetingStatus.ProtocolReady;
            await _repo.SaveAsync(meeting, ct);
            await _repo.LogAsync(meeting.Id, "LLM", "OK", null, ct);
        }
        catch (Exception ex)
        {
            meeting.Status = MeetingStatus.Failed;
            meeting.ErrorMessage = ex.Message;
            await _repo.SaveAsync(meeting, CancellationToken.None);
            await _repo.LogAsync(meeting.Id, "Pipeline", "Error", ex.Message, CancellationToken.None);
            throw;
        }
        return meeting;
    }

    private static string Norm(string s) => new string(s.ToLowerInvariant()
        .Where(char.IsLetterOrDigit).ToArray());

    /// <summary>Убирает дубликаты тем/решений/поручений, возникшие из-за перекрывающихся чанков.</summary>
    public static void Deduplicate(Meeting m)
    {
        m.Topics = m.Topics.GroupBy(t => Norm(t.Title)).Select(g => g.First()).ToList();
        m.Decisions = m.Decisions.GroupBy(d => Norm(d.Content)).Select(g => g.First()).ToList();
        m.ActionItems = m.ActionItems.GroupBy(a => Norm(a.Description)).Select(g => g.First()).ToList();
    }
}