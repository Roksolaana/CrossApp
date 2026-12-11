using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace Api.Tests;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private const string ConnectionVariable = "ConnectionStrings__AppDb";

    private readonly string _dbPath =
        Path.Combine(Path.GetTempPath(), $"crossapp-tests-{Guid.NewGuid():N}.db");

    public ApiFactory()
    {
        Environment.SetEnvironmentVariable(ConnectionVariable, $"Data Source={_dbPath}");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (!disposing)
            return;

        Environment.SetEnvironmentVariable(ConnectionVariable, null);
        SqliteConnection.ClearAllPools();

        foreach (var suffix in new[] { "", "-shm", "-wal" })
        {
            try
            {
                File.Delete(_dbPath + suffix);
            }
            catch (IOException)
            {
            }
        }
    }
}
