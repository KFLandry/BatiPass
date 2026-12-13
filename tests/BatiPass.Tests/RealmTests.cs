using System.Text.Json;
using BatiPass.Shared;

namespace BatiPass.Tests;

public class RealmTests
{
    [Fact]
    public void RealmImportDefinesApplicationRoles()
    {
        using var realm = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "batipass-realm.json")));
        var roles = realm.RootElement.GetProperty("roles").GetProperty("realm")
            .EnumerateArray().Select(role => role.GetProperty("name").GetString()).ToArray();

        Assert.Contains(Roles.SousTraitant, roles);
        Assert.Contains(Roles.AdminConformite, roles);
    }
}
