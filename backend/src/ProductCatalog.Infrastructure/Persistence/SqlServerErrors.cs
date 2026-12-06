using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ProductCatalog.Infrastructure.Persistence;

// The constraints are the real guards behind the service pre-checks (CLAUDE.md, backend rules).
internal static class SqlServerErrors
{
    private const int DuplicateKeyInUniqueIndex = 2601;
    private const int DuplicateKeyInUniqueConstraint = 2627;
    private const int ConstraintConflict = 547;

    public static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: DuplicateKeyInUniqueIndex or DuplicateKeyInUniqueConstraint };

    // 547 is raised for foreign keys and CHECK constraints; only foreign keys are expected here.
    public static bool IsForeignKeyViolation(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: ConstraintConflict } sql
        && sql.Message.Contains("FK_", StringComparison.Ordinal);
}
