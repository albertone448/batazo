using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Batazo.Infrastructure.Persistence;

public static class PostgresErrorHelper
{
    public const string UniqueViolationSqlState = "23505";

    public static bool IsUniqueViolation(DbUpdateException exception, string? constraintName = null)
    {
        if (exception.InnerException is not PostgresException pg || pg.SqlState != UniqueViolationSqlState)
        {
            return false;
        }

        return constraintName is null
            || string.Equals(pg.ConstraintName, constraintName, StringComparison.OrdinalIgnoreCase);
    }
}
