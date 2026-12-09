using System.Windows;
using MeetingProtocol.Core.Application;
using MeetingProtocol.Core.Interfaces;
using MeetingProtocol.Infrastructure.Database;
using MeetingProtocol.Infrastructure.Export;
using MeetingProtocol.Infrastructure.Llm;
using MeetingProtocol.Infrastructure.Media;
using MeetingProtocol.Infrastructure.SpeechRecognition;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MeetingProtocolApp;

public partial class App : System.Windows.Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var cfg = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false).Build();

        var sc = new ServiceCollection();
        sc.AddDbContextFactory<MeetingProtocolDbContext>(o => o.UseNpgsql(cfg.GetConnectionString("Default")));
        sc.AddSingleton<IMeetingRepository, MeetingRepository>();
        sc.AddSingleton<IMediaProcessingService>(_ => new FFmpegMediaProcessingService(cfg["Paths:FFmpeg"]!));
        sc.AddSingleton<ISpeechRecognitionService>(_ => new WhisperSpeechRecognitionService(cfg["Paths:WhisperModel"]!));
        sc.AddSingleton<ILlmProtocolService>(_ => new OllamaLlmProtocolService(cfg["Llm:BaseUrl"]!, cfg["Llm:Model"]!));
        sc.AddSingleton(sp => new MeetingProcessingService(
            sp.GetRequiredService<IMeetingRepository>(), sp.GetRequiredService<IMediaProcessingService>(),
            sp.GetRequiredService<ISpeechRecognitionService>(), sp.GetRequiredService<ILlmProtocolService>(),
            cfg["Paths:Storage"]!));
        sc.AddSingleton<MarkdownProtocolExporter>();
        sc.AddSingleton<DocxProtocolExporter>();
        Services = sc.BuildServiceProvider();

        try
        {
            using var scope = Services.CreateScope();
            var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<MeetingProtocolDbContext>>();
            using var db = factory.CreateDbContext();
            if (db.Database.GetMigrations().Any())
                db.Database.Migrate();
            else
                db.Database.EnsureCreated();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine("Инициализация БД не выполнена: " + ex.Message);
        }
    }
}