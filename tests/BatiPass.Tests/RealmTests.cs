using System.Text.Json;
using BatiPass.Shared;

namespace BatiPass.Tests;

public class RealmTests
{
    private static readonly JsonElement Realm = ReadJson("batipass-realm.json");
    private static readonly JsonElement Web = Named(Realm, "clients", "clientId", "batipass-web");

    private static JsonElement ReadJson(string name) =>
        JsonSerializer.Deserialize<JsonElement>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, name))
        );

    private static JsonElement Named(
        JsonElement root,
        string collection,
        string key,
        string value
    ) =>
        Assert.Single(root.GetProperty(collection).EnumerateArray(), item =>
            item.GetProperty(key).GetString() == value
        );

    private static string[] Values(JsonElement root, string key) =>
        root.GetProperty(key).Deserialize<string[]>()!;

    [Fact]
    public void RealmImportDefinesApplicationRoles()
    {
        Assert.Equal("batipass", Realm.GetProperty("realm").GetString());
        Assert.True(Realm.GetProperty("enabled").GetBoolean());
        Assert.False(Realm.GetProperty("registrationAllowed").GetBoolean());
        var roles = Realm.GetProperty("roles");
        Named(roles, "realm", "name", Roles.SousTraitant);
        Named(roles, "realm", "name", Roles.AdminConformite);
    }

    [Fact]
    public void WebIsConfidentialAndOnlyUsesAuthorizationCodeWithPkce()
    {
        Assert.True(Web.GetProperty("enabled").GetBoolean());
        Assert.True(Web.GetProperty("standardFlowEnabled").GetBoolean());
        Assert.Equal("openid-connect", Web.GetProperty("protocol").GetString());
        Assert.Equal("client-secret", Web.GetProperty("clientAuthenticatorType").GetString());
        Assert.False(Web.TryGetProperty("secret", out _));
        foreach (
            var flag in new[]
            {
                "publicClient",
                "implicitFlowEnabled",
                "directAccessGrantsEnabled",
                "serviceAccountsEnabled",
                "fullScopeAllowed",
            }
        )
            Assert.False(Web.GetProperty(flag).GetBoolean(), flag);

        var attributes = Web.GetProperty("attributes");
        Assert.Equal("S256", attributes.GetProperty("pkce.code.challenge.method").GetString());
        var url = ReadJson("web-launchSettings.json")
            .GetProperty("profiles")
            .GetProperty("https")
            .GetProperty("applicationUrl")
            .GetString()!
            .Split(';')
            .Single(u => u.StartsWith("https://"));
        Assert.Equal($"{url}/signin-oidc", Assert.Single(Values(Web, "redirectUris")));
        Assert.Equal(
            $"{url}/signout-callback-oidc",
            attributes.GetProperty("post.logout.redirect.uris").GetString()
        );
    }

    [Fact]
    public void FreshRealmIncludesAllRequestedScopesAndIdentityMappers()
    {
        // Keycloak ignores references to missing scopes on a fresh realm import.
        var scopes = Values(Web, "defaultClientScopes");
        foreach (var name in scopes)
            Named(Realm, "clientScopes", "name", name);

        Assert.Contains("basic", scopes);
        Assert.Contains("profile", scopes);
        var basic = Named(Realm, "clientScopes", "name", "basic");
        var subject = Named(basic, "protocolMappers", "protocolMapper", "oidc-sub-mapper");
        Assert.Equal(
            "true",
            subject.GetProperty("config").GetProperty("access.token.claim").GetString()
        );
        var profile = Named(Realm, "clientScopes", "name", "profile");
        var username = Named(profile, "protocolMappers", "name", "username").GetProperty("config");
        Assert.Equal("preferred_username", username.GetProperty("claim.name").GetString());
        Named(profile, "protocolMappers", "protocolMapper", "oidc-full-name-mapper");
    }

    [Fact]
    public void OnlyAccessTokensTargetTheApiAndBothTokensCarryTheRole()
    {
        const string api = "batipass-api";
        Assert.Contains(api, Values(Web, "defaultClientScopes"));
        var scope = Named(Realm, "clientScopes", "name", api);
        var audience = Named(scope, "protocolMappers", "protocolMapper", "oidc-audience-mapper")
            .GetProperty("config");
        Assert.Equal(api, audience.GetProperty("included.custom.audience").GetString());
        Assert.Equal("true", audience.GetProperty("access.token.claim").GetString());
        Assert.Equal("false", audience.GetProperty("id.token.claim").GetString());

        var roles = Named(
                scope,
                "protocolMappers",
                "protocolMapper",
                "oidc-usermodel-realm-role-mapper"
            )
            .GetProperty("config");
        Assert.Equal("role", roles.GetProperty("claim.name").GetString());
        foreach (var key in new[] { "multivalued", "access.token.claim", "id.token.claim" })
            Assert.Equal("true", roles.GetProperty(key).GetString());

        var mapping = Named(Realm, "scopeMappings", "client", "batipass-web");
        Assert.Equal(
            new[] { Roles.AdminConformite, Roles.SousTraitant },
            Values(mapping, "roles").Order()
        );
    }

    [Fact]
    public void DemoAccountsHaveDistinctIdentitiesAndNoStoredCredentials()
    {
        var users = Realm.GetProperty("users").EnumerateArray().ToArray();
        Assert.Equal(3, users.Length);
        Assert.Distinct(users.Select(u => u.GetProperty("id").GetGuid()));
        foreach (var user in users)
        {
            Assert.True(user.GetProperty("enabled").GetBoolean());
            Assert.False(user.TryGetProperty("credentials", out _));
            Assert.Contains("UPDATE_PASSWORD", Values(user, "requiredActions"));
        }
    }

    [Theory]
    [InlineData("camille", Roles.SousTraitant)]
    [InlineData("nabil", Roles.SousTraitant)]
    [InlineData("ines", Roles.AdminConformite)]
    public void DemoAccountsHaveOneExpectedRole(string login, string role)
    {
        var user = Named(Realm, "users", "username", login);
        Assert.Equal(role, Assert.Single(Values(user, "realmRoles")));
    }
}
