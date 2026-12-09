using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using MeetingProtocol.Core.Domain;
using System.IO;

namespace MeetingProtocol.Infrastructure.Export;

/// <summary>Экспорт протокола встречи в формат DOCX (Open XML).</summary>
public class DocxProtocolExporter
{
    public async Task<string> ExportAsync(Meeting m, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var fs = File.Create(path);
        Build(m, fs);
        return path;
    }

    public void Build(Meeting m, Stream stream)
    {
        using var doc = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document);
        var main = doc.AddMainDocumentPart();
        main.Document = new Document();
        var body = main.Document.AppendChild(new Body());

        body.AppendChild(Heading($"Протокол встречи: {m.Title}", 1));
        body.AppendChild(Paragraph($"Дата обработки: {m.CreatedAt.ToLocalTime():dd.MM.yyyy HH:mm}", italic: true));

        body.AppendChild(Heading("Краткое резюме", 2));
        body.AppendChild(Paragraph(m.Summary ?? "—"));

        body.AppendChild(Heading("Темы обсуждения", 2));
        if (m.Topics.Count == 0) body.AppendChild(Paragraph("—"));
        foreach (var t in m.Topics)
            body.AppendChild(Bullet($"{t.Title} — {t.Description}"));

        body.AppendChild(Heading("Принятые решения", 2));
        if (m.Decisions.Count == 0) body.AppendChild(Paragraph("—"));
        foreach (var d in m.Decisions)
            body.AppendChild(Bullet($"{d.Content} ({Fmt(d.SourceStartTime)})"));

        body.AppendChild(Heading("Поручения", 2));
        if (m.ActionItems.Count > 0)
            body.AppendChild(BuildActionTable(m.ActionItems));
        else
            body.AppendChild(Paragraph("—"));
    }

    private static Paragraph Heading(string text, int level) => new(
        new Run(new Text(text) { Space = SpaceProcessingModeValues.Preserve }))
    { ParagraphProperties = new ParagraphProperties(new ParagraphStyleId { Val = $"Heading{level}" }) };

    private static Paragraph Paragraph(string text, bool italic = false)
    {
        var run = new Run();
        if (italic) run.AppendChild(new Italic());
        run.AppendChild(new Text(text) { Space = SpaceProcessingModeValues.Preserve });
        return new Paragraph(run);
    }

    private static Paragraph Bullet(string text) => new(
        new ParagraphProperties(new ParagraphStyleId { Val = "ListParagraph" }),
        new Run(new Text("• " + text) { Space = SpaceProcessingModeValues.Preserve }));

    private static Table BuildActionTable(List<ActionItem> items)
    {
        var table = new Table(new TableProperties(
            new TableBorders(
                new TopBorder { Val = BorderValues.Single, Size = 4 },
                new BottomBorder { Val = BorderValues.Single, Size = 4 },
                new LeftBorder { Val = BorderValues.Single, Size = 4 },
                new RightBorder { Val = BorderValues.Single, Size = 4 },
                new InsideHorizontalBorder { Val = BorderValues.Single, Size = 4 },
                new InsideVerticalBorder { Val = BorderValues.Single, Size = 4 })));

        table.AppendChild(HeaderRow("Задача", "Ответственный", "Срок", "Приоритет"));
        foreach (var a in items)
            table.AppendChild(Row(a.Description, a.Assignee ?? "—", a.DueDate ?? "—", a.Priority ?? "—"));
        return table;
    }

    private static TableRow HeaderRow(params string[] cells)
    {
        var row = new TableRow();
        foreach (var c in cells)
            row.AppendChild(new TableCell(new Paragraph(new Run(new Bold(), new Text(c)))));
        return row;
    }

    private static TableRow Row(params string[] cells)
    {
        var row = new TableRow();
        foreach (var c in cells)
            row.AppendChild(new TableCell(new Paragraph(new Text(c) { Space = SpaceProcessingModeValues.Preserve })));
        return row;
    }

    private static string Fmt(double s) => TimeSpan.FromSeconds(s).ToString(@"hh\:mm\:ss");
}
