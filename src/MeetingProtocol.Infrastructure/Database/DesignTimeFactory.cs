using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MeetingProtocol.Infrastructure.Database;

public class DesignTimeFactory : IDesignTimeDbContextFactory<MeetingProtocolDbContext>
{
    public MeetingProtocolDbContext CreateDbContext(string[] args)
    {
        var password = Environment.GetEnvironmentVariable("MEETING_DB_PASSWORD") ?? "Dcfv-147";
        var opts = new DbContextOptionsBuilder<MeetingProtocolDbContext>()
            .UseNpgsql($"Host=localhost;Port=5432;Database=meeting_protocol_db;Username=meeting_app;Password={password}")
            .Options;
        return new MeetingProtocolDbContext(opts);
    }
}