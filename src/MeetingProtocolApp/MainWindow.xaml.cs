using System.IO;
using System.Windows;
using Microsoft.Win32;
using Microsoft.Extensions.DependencyInjection;
using MeetingProtocol.Core.Application;
using MeetingProtocol.Core.Domain;
using MeetingProtocol.Infrastructure.Export;

namespace MeetingProtocolApp;

public partial class MainWindow : Window
{
    private readonly MeetingProcessingService _processing = App.Services.GetRequiredService<MeetingProcessingService>();
    private readonly MarkdownProtocolExporter _exporter = App.Services.GetRequiredService<MarkdownProtocolExporter>();
    private Meeting? _current;

    public MainWindow() => InitializeComponent();

    private async void OpenBtn_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "Аудио/видео|*.mp3;*.wav;*.m4a;*.mp4;*.mkv;*.mov;*.ogg;*.flac" };
        if (dlg.ShowDialog() != true) return;

        OpenBtn.IsEnabled = false; ExportBtn.IsEnabled = false;
        var progress = new Progress<string>(s => StatusText.Text = s);
        try
        {
            _current = await Task.Run(() => _processing.ProcessAsync(dlg.FileName, TitleBox.Text, progress, CancellationToken.None));
            ResultBox.Text = _exporter.Build(_current);
            StatusText.Text = "Готово";
            ExportBtn.IsEnabled = true;
        }
        catch (Exception ex)
        {
            StatusText.Text = "Ошибка";
            MessageBox.Show(ex.Message, "Ошибка обработки", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally { OpenBtn.IsEnabled = true; }
    }

    private async void ExportBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_current == null) return;
        var dlg = new SaveFileDialog { Filter = "Markdown|*.md", FileName = "protocol.md" };
        if (dlg.ShowDialog() == true)
        {
            await _exporter.ExportAsync(_current, dlg.FileName);
            StatusText.Text = "Сохранено: " + dlg.FileName;
        }
    }
}