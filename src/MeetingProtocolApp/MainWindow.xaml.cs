using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using Microsoft.Extensions.DependencyInjection;
using MeetingProtocol.Core.Application;
using MeetingProtocol.Core.Domain;
using MeetingProtocol.Core.Interfaces;
using MeetingProtocol.Infrastructure.Export;

namespace MeetingProtocolApp;

public partial class MainWindow : Window
{
    private readonly MeetingProcessingService _processing = App.Services.GetRequiredService<MeetingProcessingService>();
    private readonly MarkdownProtocolExporter _mdExporter = App.Services.GetRequiredService<MarkdownProtocolExporter>();
    private readonly DocxProtocolExporter _docxExporter = App.Services.GetRequiredService<DocxProtocolExporter>();
    private readonly IMeetingRepository _repo = App.Services.GetRequiredService<IMeetingRepository>();

    private CancellationTokenSource? _cts;
    private Meeting? _current;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += async (_, _) => await RefreshHistoryAsync();
    }

    private sealed record HistoryItem(Guid Id, string Display)
    {
        public override string ToString() => Display;
    }

    private async void OpenBtn_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "Аудио/видео|*.mp3;*.wav;*.m4a;*.mp4;*.mkv;*.mov;*.ogg;*.flac" };
        if (dlg.ShowDialog() != true) return;

        SetBusy(true);
        _cts = new CancellationTokenSource();
        // Progress<T> захватывает SynchronizationContext только если создан в UI-потоке.
        // Создаём через Dispatcher и обновляем статус тоже через Dispatcher —
        // это исключает InvalidOperationException про доступ к объекту из другого потока.
        var dispatcher = Dispatcher;
        var progress = await dispatcher.InvokeAsync(() =>
            new Progress<string>(s => dispatcher.InvokeAsync(() => StatusText.Text = s)));
        var title = TitleBox.Text; // читаем с элемента в UI-потоке до запуска фоновой задачи
        try
        {
            // Правильное делегирование: Task.Run внутри awaits, а не await над вложенной Task
            _current = await Task.Run(() =>
                _processing.ProcessAsync(dlg.FileName, title, progress, _cts.Token),
                _cts.Token);
            ResultBox.Text = _mdExporter.Build(_current);
            StatusText.Text = "Готово";
            ExportMdBtn.IsEnabled = true;
            ExportDocxBtn.IsEnabled = true;
            await RefreshHistoryAsync();
        }
        catch (OperationCanceledException)
        {
            StatusText.Text = "Обработка отменена";
        }
        catch (Exception ex)
        {
            StatusText.Text = "Ошибка";
            MessageBox.Show(ex.Message, "Ошибка обработки", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            SetBusy(false);
            _cts.Dispose();
            _cts = null;
        }
    }

    private void CancelBtn_Click(object sender, RoutedEventArgs e) => _cts?.Cancel();

    private void SetBusy(bool busy)
    {
        OpenBtn.IsEnabled = !busy;
        CancelBtn.IsEnabled = busy;
        ExportMdBtn.IsEnabled = !busy && _current != null;
        ExportDocxBtn.IsEnabled = !busy && _current != null;
    }

    private async void ExportMdBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_current == null) return;
        var dlg = new SaveFileDialog { Filter = "Markdown|*.md", FileName = "protocol.md" };
        if (dlg.ShowDialog() == true)
        {
            await _mdExporter.ExportAsync(_current, dlg.FileName);
            StatusText.Text = "Сохранено: " + dlg.FileName;
        }
    }

    private async void ExportDocxBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_current == null) return;
        var dlg = new SaveFileDialog { Filter = "Word|*.docx", FileName = "protocol.docx" };
        if (dlg.ShowDialog() == true)
        {
            await _docxExporter.ExportAsync(_current, dlg.FileName);
            StatusText.Text = "Сохранено: " + dlg.FileName;
        }
    }

    private async void RefreshBtn_Click(object sender, RoutedEventArgs e) => await RefreshHistoryAsync();

    private async Task RefreshHistoryAsync()
    {
        try
        {
            var meetings = await _repo.ListAsync(CancellationToken.None);
            HistoryList.ItemsSource = meetings.Select(m => new HistoryItem(
                m.Id, $"{m.CreatedAt.ToLocalTime():dd.MM.yyyy HH:mm} — {m.Title} [{m.Status}]")).ToList();
        }
        catch (Exception ex)
        {
            StatusText.Text = "История недоступна: " + ex.Message;
        }
    }

    private async void HistoryList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (HistoryList.SelectedItem is not HistoryItem item) return;
        try
        {
            var meeting = await _repo.GetAsync(item.Id, CancellationToken.None);
            if (meeting == null) return;
            _current = meeting;
            ResultBox.Text = _mdExporter.Build(meeting);
            ExportMdBtn.IsEnabled = true;
            ExportDocxBtn.IsEnabled = meeting.Status == MeetingStatus.ProtocolReady;
            StatusText.Text = $"Встреча: {meeting.Title} ({meeting.Status})";
        }
        catch (Exception ex)
        {
            StatusText.Text = "Ошибка загрузки встречи: " + ex.Message;
        }
    }
}
