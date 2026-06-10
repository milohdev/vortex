using Microsoft.EntityFrameworkCore;

namespace Vortex.Data;

// Applies snake_case column naming to all properties that don't have an explicit column name set.
// Avoids a dependency on EFCore.NamingConventions which may not yet have a .NET 10 release.
internal static class DbNamingConvention
{
    internal static void Apply(ModelBuilder modelBuilder)
    {
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var prop in entity.GetProperties())
            {
                if (prop.GetColumnName() == prop.Name)
                    prop.SetColumnName(ToSnakeCase(prop.Name));
            }
        }
    }

    private static string ToSnakeCase(string name) =>
        string.Concat(name.Select((c, i) =>
            i > 0 && char.IsUpper(c) ? "_" + char.ToLower(c) : char.ToLower(c).ToString()));
}
