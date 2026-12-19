using BatiPass.Shared;
using Microsoft.EntityFrameworkCore;

namespace BatiPass.ApiService.Data;

public sealed class BatiPassDbContext(DbContextOptions<BatiPassDbContext> options)
    : DbContext(options)
{
    public DbSet<Entreprise> Entreprises => Set<Entreprise>();

    public DbSet<DocumentVigilance> DocumentsVigilance => Set<DocumentVigilance>();

    public DbSet<Chantier> Chantiers => Set<Chantier>();
    public DbSet<FactureSituation> FacturesSituations => Set<FactureSituation>();
    public DbSet<AnomalieAudit> AnomaliesAudit => Set<AnomalieAudit>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var entreprise = modelBuilder.Entity<Entreprise>();
        entreprise.ToTable("Entreprises");
        entreprise.HasKey(x => x.Id);
        entreprise.Property(x => x.ProprietaireSub).HasMaxLength(255).IsRequired();
        entreprise.Property(x => x.RaisonSociale).HasMaxLength(200).IsRequired();
        entreprise.Property(x => x.Siret).HasMaxLength(14).IsRequired();
        entreprise.Property(x => x.Metier).HasMaxLength(100).IsRequired();
        entreprise.Property(x => x.EmailContact).HasMaxLength(320).IsRequired();
        entreprise.HasIndex(x => x.ProprietaireSub).IsUnique();
        entreprise.HasIndex(x => x.Siret).IsUnique();
        entreprise.HasData(
            new Entreprise
            {
                Id = Guid.Parse("f64ce8c9-85f4-4c06-b054-6bdd29958407"),
                ProprietaireSub = "4265952c-2aa7-4974-a6a1-f3b2db6cf0e8",
                RaisonSociale = "Camille Bâtiment (démonstration)",
                Siret = "12345678901237",
                Metier = "Maçonnerie",
                EmailContact = "camille@batipass.example",
            }
        );

        var document = modelBuilder.Entity<DocumentVigilance>();
        document.ToTable("DocumentsVigilance");
        document.HasKey(x => x.Id);
        document.Property(x => x.Type).HasMaxLength(40).IsRequired();
        document.Property(x => x.Reference).HasMaxLength(100).IsRequired();
        document.Property(x => x.CleStockage).HasMaxLength(64).IsRequired();
        document
            .Property(x => x.StatutValidation)
            .HasMaxLength(20)
            .HasDefaultValue(StatutsDocument.EnAttente)
            .IsRequired();
        document.Property(x => x.MotifRefus).HasMaxLength(500);
        document.Property(x => x.DateDepotUtc).HasDefaultValueSql("CURRENT_TIMESTAMP");
        document.HasIndex(x => new { x.EntrepriseId, x.DateDepotUtc });
        document.HasIndex(x => x.CleStockage).IsUnique();
        document
            .HasOne(x => x.Entreprise)
            .WithMany(x => x.DocumentsVigilance)
            .HasForeignKey(x => x.EntrepriseId)
            .OnDelete(DeleteBehavior.Cascade);
        document
            .HasOne(x => x.DocumentPrecedent)
            .WithMany()
            .HasForeignKey(x => x.RemplaceDocumentId)
            .OnDelete(DeleteBehavior.Restrict);

        var chantier = modelBuilder.Entity<Chantier>();
        var situation = modelBuilder.Entity<FactureSituation>();
        situation.HasOne<Chantier>().WithMany().HasForeignKey(x => x.ChantierId);
        situation.HasIndex(x => new { x.ChantierId, x.Id });
        situation.HasMany(x => x.Anomalies).WithOne().HasForeignKey(x => x.FactureSituationId);
        chantier.ToTable("Chantiers");
        chantier.HasKey(x => x.Id);
        chantier.Property(x => x.Nom).HasMaxLength(160).IsRequired();
        chantier.Property(x => x.ClientNom).HasMaxLength(200).IsRequired();
        chantier.Property(x => x.ClientSiret).HasMaxLength(14).IsRequired();
        chantier.Property(x => x.TypeMarche).HasMaxLength(20).IsRequired();
        chantier.Property(x => x.CodeServiceChorus).HasMaxLength(100);
        chantier.Property(x => x.NumeroEngagement).HasMaxLength(100);
        chantier.HasIndex(x => x.EntrepriseId);
        chantier
            .HasOne(x => x.Entreprise)
            .WithMany()
            .HasForeignKey(x => x.EntrepriseId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
