using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Uploads.Core.Entities;
using Uploads.Infrastructure.Persistence;

namespace Uploads.Tests.Support;

// One in-memory SQLite database per test class instance.
// SQLite is used (not the EF InMemory provider) because the code uses ExecuteUpdateAsync.
public sealed class TestDb : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<UploadsDbContext> _options;

    public TestDb()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        _options = new DbContextOptionsBuilder<UploadsDbContext>()
            .UseSqlite(_connection)
            .Options;

        using var db = NewContext();
        db.Database.EnsureCreated();
    }

    public UploadsDbContext NewContext() => new(_options);

    public async Task SaveAsync(params Job[] jobs)
    {
        await using var db = NewContext();
        db.Jobs.AddRange(jobs);
        await db.SaveChangesAsync();
    }

    // Always read with a fresh context, so we see what is really in the database.
    public async Task<JobDocument> GetDocumentAsync(Guid id)
    {
        await using var db = NewContext();
        return await db.JobDocuments.AsNoTracking().SingleAsync(d => d.Id == id);
    }

    public void Dispose() => _connection.Dispose();
}
