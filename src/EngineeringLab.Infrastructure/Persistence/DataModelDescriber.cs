using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace EngineeringLab.Infrastructure.Persistence;

public sealed record ColumnDescription(string Name, string Type, bool Nullable, string? Key);

public sealed record TableDescription(string Name, IReadOnlyList<ColumnDescription> Columns, IReadOnlyList<IReadOnlyList<string>> UniqueIndexes);

public sealed record ForeignKeyDescription(string FromTable, string FromColumn, string ToTable, string ToColumn);

public sealed record DataModelDescription(IReadOnlyList<TableDescription> Tables, IReadOnlyList<ForeignKeyDescription> ForeignKeys);

/// <summary>
/// Describes the tables as the database model defines them, so a diagram drawn from this can never disagree
/// with the schema the migrations build.
/// </summary>
public static class DataModelDescriber
{
    public static DataModelDescription Describe(LabDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);

        var entities = db.Model.GetEntityTypes().Where(e => e.GetTableName() is not null).OrderBy(e => e.GetSchema() is null ? e.GetTableName() : $"{e.GetSchema()}.{e.GetTableName()}", StringComparer.Ordinal).ToList();
        var tables = new List<TableDescription>();
        var foreignKeys = new List<ForeignKeyDescription>();

        foreach (var entity in entities)
        {
            var table = StoreObjectIdentifier.Table(entity.GetTableName()!, entity.GetSchema());
            // Keys first (primary, then foreign), then the rest in the order the model gives them.
            var columns = entity.GetProperties().OrderBy(p => p.IsPrimaryKey() ? 0 : p.IsForeignKey() ? 1 : 2).Select(p => new ColumnDescription(
                p.GetColumnName(table)!,
                p.GetColumnType(),
                p.IsNullable,
                p.IsPrimaryKey() ? "PK" : p.IsForeignKey() ? "FK" : null)).ToList();
            var unique = entity.GetIndexes().Where(i => i.IsUnique)
                .Select(i => (IReadOnlyList<string>)[.. i.Properties.Select(p => p.GetColumnName(table)!)])
                .ToList();
            tables.Add(new TableDescription(entity.GetSchema() is null ? entity.GetTableName()! : $"{entity.GetSchema()}.{entity.GetTableName()}", columns, unique));

            foreach (var fk in entity.GetForeignKeys())
            {
                var principal = StoreObjectIdentifier.Table(fk.PrincipalEntityType.GetTableName()!, fk.PrincipalEntityType.GetSchema());
                foreignKeys.Add(new ForeignKeyDescription(
                    entity.GetTableName()!,
                    fk.Properties[0].GetColumnName(table)!,
                    fk.PrincipalEntityType.GetTableName()!,
                    fk.PrincipalKey.Properties[0].GetColumnName(principal)!));
            }
        }

        return new DataModelDescription(tables, foreignKeys);
    }
}
