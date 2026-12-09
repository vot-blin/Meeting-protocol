using MeetingProtocol.Core.Domain;
using Microsoft.EntityFrameworkCore;

namespace MeetingProtocol.Infrastructure.Database;

public class MeetingProtocolDbContext : DbContext
{
    public MeetingProtocolDbContext(DbContextOptions<MeetingProtocolDbContext> options) : base(options) { }

    public DbSet<Meeting> Meetings => Set<Meeting>();
    public DbSet<TranscriptSegment> TranscriptSegments => Set<TranscriptSegment>();
    public DbSet<ProtocolTopic> ProtocolTopics => Set<ProtocolTopic>();
    public DbSet<ProtocolDecision> ProtocolDecisions => Set<ProtocolDecision>();
    public DbSet<ActionItem> ActionItems => Set<ActionItem>();
    public DbSet<ProcessingLog> ProcessingLogs => Set<ProcessingLog>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Meeting>(e =>
        {
            e.ToTable("meetings");
            e.Property(x => x.Title).HasMaxLength(255);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
            e.HasMany(x => x.Segments).WithOne().HasForeignKey(x => x.MeetingId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Topics).WithOne().HasForeignKey(x => x.MeetingId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Decisions).WithOne().HasForeignKey(x => x.MeetingId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.ActionItems).WithOne().HasForeignKey(x => x.MeetingId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Logs).WithOne().HasForeignKey(x => x.MeetingId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<TranscriptSegment>().ToTable("transcript_segments");
        b.Entity<ProtocolTopic>().ToTable("protocol_topics");
        b.Entity<ProtocolDecision>().ToTable("protocol_decisions");
        b.Entity<ActionItem>().ToTable("action_items");
        b.Entity<ProcessingLog>().ToTable("processing_logs");

        // Индексы для типовых запросов (история встреч, сегменты встречи)
        b.Entity<Meeting>().HasIndex(x => x.CreatedAt);
        b.Entity<TranscriptSegment>().HasIndex(x => x.MeetingId);
        b.Entity<ProcessingLog>().HasIndex(x => x.MeetingId);
    }
}