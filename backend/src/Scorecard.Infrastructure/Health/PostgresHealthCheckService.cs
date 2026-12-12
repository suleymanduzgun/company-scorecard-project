using Microsoft.Extensions.Configuration;
using Npgsql;
using Scorecard.Application.Health;

namespace Scorecard.Infrastructure.Health;

public sealed class PostgresHealthCheckService(IConfiguration configuration) : IHealthCheckService
{
    public async Task<bool> CanConnectDatabaseAsync(CancellationToken cancellationToken)
    {
        var connectionString = configuration.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return false;
        }

        var builder = new NpgsqlConnectionStringBuilder(connectionString)
        {
            Timeout = 3,
            CommandTimeout = 3
        };

        await using var connection = new NpgsqlConnection(builder.ConnectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = new NpgsqlCommand("SELECT 1", connection);
        var result = await command.ExecuteScalarAsync(cancellationToken);
        return result is not null;
    }
}
