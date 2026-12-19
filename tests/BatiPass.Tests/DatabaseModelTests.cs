using BatiPass.ApiService.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace BatiPass.Tests;

public sealed class DatabaseModelTests
{
    [Fact]
    public void Entreprise_indexes_are_unique_and_demo_seed_belongs_to_camille()
    {
        var options = new DbContextOptionsBuilder<BatiPassDbContext>()
            .UseNpgsql("Host=localhost;Database=batipass")
            .Options;
        using var dbContext = new BatiPassDbContext(options);
        var model = dbContext.GetService<IDesignTimeModel>().Model;
        var entityType = model.FindEntityType(typeof(Entreprise));

        Assert.NotNull(entityType);
        Assert.Contains(entityType.GetIndexes(), index =>
            index.IsUnique && index.Properties.Single().Name == nameof(Entreprise.ProprietaireSub)
        );
        Assert.Contains(entityType.GetIndexes(), index =>
            index.IsUnique && index.Properties.Single().Name == nameof(Entreprise.Siret)
        );

        var documentType = model.FindEntityType(typeof(DocumentVigilance));
        Assert.NotNull(documentType);
        Assert.Contains(documentType.GetForeignKeys(), foreignKey =>
            foreignKey.PrincipalEntityType.ClrType == typeof(Entreprise)
        );
        Assert.Contains(documentType.GetIndexes(), index =>
            index.IsUnique
            && index.Properties.Single().Name == nameof(DocumentVigilance.CleStockage)
        );

        var seed = Assert.Single(entityType.GetSeedData());
        Assert.Equal(
            "4265952c-2aa7-4974-a6a1-f3b2db6cf0e8",
            seed[nameof(Entreprise.ProprietaireSub)]
        );
        Assert.Equal("12345678901237", seed[nameof(Entreprise.Siret)]);
    }
}
