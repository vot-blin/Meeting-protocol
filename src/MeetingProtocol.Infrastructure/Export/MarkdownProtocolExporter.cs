using MeetingProtocol.Core.Domain;
using System.IO;
using System.Text;

namespace MeetingProtocol.Infrastructure.Export;

public class MarkdownProtocolExporter
{
    public string Build(Meeting m)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# Протокол встречи: {m.Title}\n");
        sb.AppendLine($"**Дата обработки:** {m.CreatedAt.ToLocalTime():dd.MM.yyyy HH:mm}\n");
        sb.AppendLine("## Краткое резюме\n").AppendLine(m.Summary ?? "—").AppendLine();
        sb.AppendLine("## Темы обсуждения\n");
        foreach (var t in m.Topics) sb.AppendLine($"- **{t.Title}** — {t.Description}");
        sb.AppendLine("\n## Принятые решения\n");
        foreach (var d in m.Decisions) sb.AppendLine($"- {d.Content} ({Fmt(d.SourceStartTime)})");
        sb.AppendLine("\n## Поручения\n");
        sb.AppendLine("| Задача | Ответственный | Срок | Приоритет |\n|---|---|---|---|");
        foreach (var a in m.ActionItems)
            sb.AppendLine($"| {Esc(a.Description)} | {Esc(a.Assignee ?? "—")} | {Esc(a.DueDate ?? "—")} | {Esc(a.Priority ?? "—")} |");
        return sb.ToString();
    }

    /// <summary>Экранирует символы, ломающие markdown-таблицы и переносы строк.</summary>
    internal static string Esc(string s) => s.Replace("|", "\\|").Replace("\r", " ").Replace("\n", " ");

    private static string Fmt(double s) => TimeSpan.FromSeconds(s).ToString(@"hh\:mm\:ss");

    public async Task<string> ExportAsync(Meeting m, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path, Build(m), Encoding.UTF8);
        return path;
    }
}