using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using BatiPass.ApiService;
using BatiPass.ApiService.Data;
using BatiPass.Shared;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BatiPass.Tests;

public sealed class WorkflowApiTests(EntrepriseApiFactory factory)
    : IClassFixture<EntrepriseApiFactory>
{
    [Theory]
    [InlineData(30, EtatEcheance.Valide)]
    [InlineData(29, EtatEcheance.A_Renouveler)]
    [InlineData(0, EtatEcheance.A_Renouveler)]
    [InlineData(-1, EtatEcheance.Expire)]
    public void LesLimitesDEcheanceSontCalculeesSurLeJourCivil(int decalage, EtatEcheance attendu)
    {
        var aujourdHui = new DateOnly(2026, 12, 19);
        var resultat = CalculEcheanceDocument.Evaluer(aujourdHui.AddDays(decalage), aujourdHui);
        Assert.Equal(attendu, resultat.Etat);
        Assert.Equal(decalage, resultat.Jours);
    }

    [Fact]
    public async Task LeDepotCreeUneNouvelleVersionPriveeEtPreserveLAncienne()
    {
        var entreprise = NouvelleEntreprise($"renouvellement-{Guid.NewGuid():N}");
        var ancien = new DocumentVigilance
        {
            Id = Guid.NewGuid(),
            EntrepriseId = entreprise.Id,
            Type = TypesDocument.Urssaf,
            Reference = "ATT-ANCIENNE",
            DateEmission = new DateOnly(2026, 6, 10),
            DateExpiration = new DateOnly(2026, 12, 10),
            CleStockage = Guid.NewGuid().ToString("N"),
            StatutValidation = StatutsDocument.Validee,
            DateDepotUtc = DateTimeOffset.UtcNow.AddDays(-180),
        };
        var stockage = factory.Services.GetRequiredService<DocumentStorage>();
        await using (var ancienPdf = new MemoryStream(Pdf))
            await stockage.EnregistrerAsync(ancien.CleStockage, ancienPdf, CancellationToken.None);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BatiPassDbContext>();
            db.Entreprises.Add(entreprise);
            db.DocumentsVigilance.Add(ancien);
            await db.SaveChangesAsync();
        }

        using var proprietaire = factory.Client(entreprise.ProprietaireSub);
        using var reponse = await proprietaire.PostAsync(
            "/api/documents",
            Formulaire(TypesDocument.Urssaf, "ATT-NOUVELLE")
        );
        Assert.Equal(HttpStatusCode.Created, reponse.StatusCode);
        var nouveauId = (await reponse.Content.ReadFromJsonAsync<DepotReponse>())!.Id;

        var documents = await proprietaire.GetFromJsonAsync<DocumentVigilanceDto[]>(
            "/api/documents"
        );
        Assert.Equal(2, documents!.Length);
        var nouvellePiece = Assert.Single(documents, document => document.Id == nouveauId);
        Assert.Equal(ancien.Id, nouvellePiece.RemplaceDocumentId);
        Assert.Equal(StatutsDocument.EnAttente, nouvellePiece.StatutValidation);
        Assert.Equal(EtatEcheance.Valide, nouvellePiece.EtatEcheance);

        using var pdf = await proprietaire.GetAsync($"/api/documents/{nouveauId:D}/fichier");
        Assert.Equal(HttpStatusCode.OK, pdf.StatusCode);
        Assert.True(pdf.Headers.CacheControl?.Private);
        Assert.True(pdf.Headers.CacheControl?.NoStore);
        Assert.Equal(
            "%PDF-1.4\n",
            Encoding.ASCII.GetString(await pdf.Content.ReadAsByteArrayAsync())
        );

        using var autre = factory.Client($"autre-{Guid.NewGuid():N}");
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await autre.GetAsync($"/api/documents/{nouveauId:D}/fichier")).StatusCode
        );
        Assert.Empty(await autre.GetFromJsonAsync<DocumentVigilanceDto[]>("/api/documents") ?? []);

        using var admin = factory.Client($"admin-{Guid.NewGuid():N}", Roles.AdminConformite);
        var dossiers = await admin.GetFromJsonAsync<DocumentAdminDto[]>("/api/admin/dossiers");
        Assert.Contains(dossiers!, dossier => dossier.Id == nouveauId);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await proprietaire.GetAsync("/api/admin/dossiers")).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await admin.PatchAsJsonAsync(
                    $"/api/admin/documents/{nouveauId:D}/decision",
                    new DecisionDocumentDto(false, " ")
                )
            ).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.OK,
            (
                await admin.PatchAsJsonAsync(
                    $"/api/admin/documents/{nouveauId:D}/decision",
                    new DecisionDocumentDto(false, "Document illisible")
                )
            ).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.Conflict,
            (
                await admin.PatchAsJsonAsync(
                    $"/api/admin/documents/{nouveauId:D}/decision",
                    new DecisionDocumentDto(true, null)
                )
            ).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.OK,
            (await admin.GetAsync($"/api/admin/documents/{nouveauId:D}/fichier")).StatusCode
        );
        var apresDecision = await proprietaire.GetFromJsonAsync<DocumentVigilanceDto[]>(
            "/api/documents"
        );
        var refusee = Assert.Single(apresDecision!, document => document.Id == nouveauId);
        Assert.Equal(StatutsDocument.Refusee, refusee.StatutValidation);
        Assert.Equal("Document illisible", refusee.MotifRefus);
        Assert.Contains(apresDecision!, document => document.Id == ancien.Id);
    }

    [Fact]
    public async Task LeDepotRefuseUnFichierQuiNestPasUnPdfEtUneDateFuture()
    {
        var entreprise = NouvelleEntreprise($"dates-{Guid.NewGuid():N}");
        await AjouterEntrepriseAsync(entreprise);
        using var client = factory.Client(entreprise.ProprietaireSub);

        using var mauvaisFichier = Formulaire(
            TypesDocument.Kbis,
            "KBIS",
            Encoding.ASCII.GetBytes("not a pdf")
        );
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.PostAsync("/api/documents", mauvaisFichier)).StatusCode
        );

        using var dateFuture = Formulaire(
            TypesDocument.Kbis,
            "KBIS",
            dateEmission: DateOnly.FromDateTime(DateTime.Today.AddDays(1))
        );
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.PostAsync("/api/documents", dateFuture)).StatusCode
        );

        using var datesIncoherentes = Formulaire(
            TypesDocument.Kbis,
            "KBIS",
            dateEmission: new DateOnly(2026, 12, 10),
            dateExpiration: new DateOnly(2026, 12, 9)
        );
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.PostAsync("/api/documents", datesIncoherentes)).StatusCode
        );

        using var tropGrand = Formulaire(
            TypesDocument.Kbis,
            "KBIS",
            new byte[(int)LimitesDocument.TailleMaximaleFichier + 1]
        );
        Assert.Equal(
            HttpStatusCode.RequestEntityTooLarge,
            (await client.PostAsync("/api/documents", tropGrand)).StatusCode
        );

        using var scope = factory.Services.CreateScope();
        Assert.Empty(
            await scope
                .ServiceProvider.GetRequiredService<BatiPassDbContext>()
                .DocumentsVigilance.Where(document => document.EntrepriseId == entreprise.Id)
                .ToListAsync()
        );
    }

    [Fact]
    public async Task LesChantiersSontValidesEtCloisonnesParEntreprise()
    {
        var entreprise = NouvelleEntreprise($"chantiers-{Guid.NewGuid():N}");
        await AjouterEntrepriseAsync(entreprise);
        using var proprietaire = factory.Client(entreprise.ProprietaireSub);
        using var autre = factory.Client($"autre-{Guid.NewGuid():N}");

        var prive = new ChantierSaisie(
            "Résidence Les Tilleuls",
            "NORD BÂTIMENT GÉNÉRAL SAS",
            "82351094600028",
            "PriveB2B",
            45000m,
            true,
            5m,
            null,
            null
        );
        using var creation = await proprietaire.PostAsJsonAsync("/api/chantiers", prive);
        Assert.Equal(HttpStatusCode.Created, creation.StatusCode);
        var chantier = (await creation.Content.ReadFromJsonAsync<ChantierDto>())!;
        Assert.Equal("82351094600028", chantier.ClientSiret);
        Assert.Null(chantier.CodeServiceChorus);

        var liste = await proprietaire.GetFromJsonAsync<ChantierDto[]>("/api/chantiers");
        Assert.Equal(chantier.Id, Assert.Single(liste!).Id);
        Assert.Empty(await autre.GetFromJsonAsync<ChantierDto[]>("/api/chantiers") ?? []);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await autre.GetAsync($"/api/chantiers/{chantier.Id:D}")).StatusCode
        );

        var publicSaisie = prive with
        {
            Nom = "Groupe scolaire Jean Jaurès",
            TypeMarche = "PublicChorus",
        };
        using var modification = await proprietaire.PutAsJsonAsync(
            $"/api/chantiers/{chantier.Id:D}",
            publicSaisie
        );
        Assert.Equal(HttpStatusCode.OK, modification.StatusCode);
        var publicChantier = await modification.Content.ReadFromJsonAsync<ChantierDto>();
        Assert.Equal("PublicChorus", publicChantier!.TypeMarche);
        Assert.Null(publicChantier.CodeServiceChorus);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await proprietaire.PostAsJsonAsync(
                    "/api/chantiers",
                    prive with
                    {
                        ClientSiret = "000",
                    }
                )
            ).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await proprietaire.PostAsJsonAsync("/api/chantiers", prive with { MontantHt = 0 })
            ).StatusCode
        );
    }

    [Fact]
    public async Task LaSyntheseEstPriveeEtSignaleLesPiecesManquantesEtExpirees()
    {
        var entreprise = NouvelleEntreprise($"synthese-{Guid.NewGuid():N}");
        await AjouterEntrepriseAsync(entreprise);
        var aujourdHui = DateOnly.FromDateTime(DateTime.Today);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BatiPassDbContext>();
            db.DocumentsVigilance.AddRange(
                new DocumentVigilance
                {
                    EntrepriseId = entreprise.Id,
                    Type = TypesDocument.Urssaf,
                    Reference = "ATT-VALIDE",
                    CleStockage = Guid.NewGuid().ToString("N"),
                    DateEmission = aujourdHui.AddDays(-20),
                    DateExpiration = aujourdHui.AddDays(10),
                    StatutValidation = StatutsDocument.Validee,
                },
                new DocumentVigilance
                {
                    EntrepriseId = entreprise.Id,
                    Type = TypesDocument.Decennale,
                    Reference = "DEC-EXPIREE",
                    CleStockage = Guid.NewGuid().ToString("N"),
                    DateEmission = aujourdHui.AddDays(-90),
                    DateExpiration = aujourdHui.AddDays(-1),
                    StatutValidation = StatutsDocument.Validee,
                },
                new DocumentVigilance
                {
                    EntrepriseId = entreprise.Id,
                    Type = TypesDocument.Kbis,
                    Reference = "KBIS-ATTENTE",
                    CleStockage = Guid.NewGuid().ToString("N"),
                    DateEmission = aujourdHui.AddDays(-2),
                    DateExpiration = aujourdHui.AddDays(90),
                    StatutValidation = StatutsDocument.EnAttente,
                }
            );
            await db.SaveChangesAsync();
        }

        using var proprietaire = factory.Client(entreprise.ProprietaireSub);
        using var autre = factory.Client($"autre-{Guid.NewGuid():N}");
        var chantier = new ChantierSaisie(
            "Synthèse de test",
            "Client",
            "82351094600028",
            "PriveB2B",
            12000m,
            false,
            0m,
            null,
            null
        );
        using var creation = await proprietaire.PostAsJsonAsync("/api/chantiers", chantier);
        var chantierId = (await creation.Content.ReadFromJsonAsync<ChantierDto>())!.Id;

        using var response = await proprietaire.GetAsync($"/api/chantiers/{chantierId:D}/synthese");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.Private);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var synthese = await response.Content.ReadFromJsonAsync<SyntheseChantierDto>();
        Assert.Equal(entreprise.Siret, synthese!.Entreprise.Siret);
        Assert.Equal(
            "Valide",
            Assert.Single(synthese.Pieces, p => p.Type == TypesDocument.Urssaf).Etat
        );
        Assert.Equal(
            "Expirée",
            Assert.Single(synthese.Pieces, p => p.Type == TypesDocument.Decennale).Etat
        );
        Assert.Equal(
            "En attente de validation",
            Assert.Single(synthese.Pieces, p => p.Type == TypesDocument.Kbis).Etat
        );
        Assert.Equal(
            "Manquante",
            Assert.Single(synthese.Pieces, p => p.Type == TypesDocument.Cibtp).Etat
        );
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await autre.GetAsync($"/api/chantiers/{chantierId:D}/synthese")).StatusCode
        );
    }

    [Theory]
    [InlineData("PriveB2B")]
    [InlineData("PublicChorus")]
    public async Task LesDiagnosticsConserventLesEchecsSansAvancerLeChantier(string marche)
    {
        var entreprise = NouvelleEntreprise(Guid.NewGuid().ToString());
        await AjouterEntrepriseAsync(entreprise);
        using var client = factory.Client(entreprise.ProprietaireSub);
        using var autre = factory.Client(Guid.NewGuid().ToString());
        var date = new DateOnly(2026, 12, 14);
        var chantier = new ChantierSaisie(
            "Lot 8",
            "Client",
            "82351094600028",
            marche,
            60000,
            true,
            5,
            null,
            null,
            date,
            date.AddDays(30),
            date,
            true,
            marche == "PriveB2B"
        );
        var creation = await client.PostAsJsonAsync("/api/chantiers", chantier);
        var id = (await creation.Content.ReadFromJsonAsync<ChantierDto>())!.Id;
        var route = $"/api/chantiers/{id}";
        var historique = route + "/factures";
        var audit = historique + "/auditer";
        var facture = new SituationSaisie(date, 20, 12000, 0, true, 600, "SIT-1");
        async Task<DiagnosticDto> Soumettre(SituationSaisie saisie)
        {
            using var r = await client.PostAsJsonAsync(audit, saisie);
            r.EnsureSuccessStatusCode();
            return (await r.Content.ReadFromJsonAsync<DiagnosticDto>())!;
        }
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await autre.PostAsJsonAsync(audit, facture)).StatusCode
        );
        Assert.Equal(HttpStatusCode.NotFound, (await autre.GetAsync(historique)).StatusCode);
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.PostAsJsonAsync(audit, facture with { MontantHt = 0 })).StatusCode
        );
        Assert.Empty((await client.GetFromJsonAsync<DiagnosticDto[]>(historique))!);
        var initial = await Soumettre(
            facture with
            {
                Avancement = 101,
                TauxTva = 20,
                MentionAutoliquidation = false,
            }
        );
        Assert.False(initial.Conforme);
        Assert.Contains(initial.Anomalies, a =>
            a.Titre == "Avancement" && a.Severite == "Bloquante"
        );
        Assert.Contains(initial.Anomalies, a =>
            a.Titre == (marche == "PriveB2B" ? "Taux de TVA" : "Code service")
        );
        if (marche == "PublicChorus")
            Assert.Contains(initial.Anomalies, a =>
                a.Titre == "Code service" && a.Severite == "À vérifier"
            );
        (
            await client.PutAsJsonAsync(
                route,
                chantier with
                {
                    CodeServiceChorus = "LOT",
                    NumeroEngagement = "ENG",
                }
            )
        ).EnsureSuccessStatusCode();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BatiPassDbContext>();
        foreach (var type in new[] { TypesDocument.Urssaf, TypesDocument.Decennale })
        {
            db.DocumentsVigilance.Add(
                new DocumentVigilance
                {
                    EntrepriseId = entreprise.Id,
                    Type = type,
                    Reference = "TEST",
                    CleStockage = Guid.NewGuid().ToString(),
                    DateEmission = date,
                    DateExpiration = date.AddDays(1),
                    StatutValidation =
                        type == TypesDocument.Urssaf
                            ? StatutsDocument.EnAttente
                            : StatutsDocument.Validee,
                }
            );
        }
        await db.SaveChangesAsync();
        var piecesManquantes = await Soumettre(facture with { MontantRetenue = 500 });
        Assert.Contains(piecesManquantes.Anomalies, a => a.Titre == "Contrôle URSSAF");
        Assert.False(piecesManquantes.Conforme);
        var piece = await db.DocumentsVigilance.SingleAsync(d =>
            d.EntrepriseId == entreprise.Id && d.Type == TypesDocument.Urssaf
        );
        piece.StatutValidation = StatutsDocument.Validee;
        await db.SaveChangesAsync();
        var avantSignature = await Soumettre(facture with { DateFacture = date.AddDays(-1) });
        Assert.True(avantSignature.Conforme);
        Assert.Contains(avantSignature.Anomalies, a => a.Titre == "Contrôle URSSAF");
        var controleDansLaPeriode = await Soumettre(
            facture with
            {
                Avancement = 40,
                DateFacture = date.AddDays(2),
                MontantRetenue = 500,
            }
        );
        Assert.False(controleDansLaPeriode.Conforme);
        Assert.DoesNotContain(controleDansLaPeriode.Anomalies, a => a.Titre == "Contrôle URSSAF");
        Assert.True((await Soumettre(facture with { Avancement = 40 })).Conforme);
        var suite = facture with { Avancement = 60, DateFacture = date.AddDays(1) };
        var bloque = await Soumettre(suite with { MontantRetenue = 500 });
        Assert.Contains(bloque.Anomalies, a => a.Titre == "Retenue de garantie");
        Assert.True((await Soumettre(suite)).Conforme);
        foreach (var valeur in new[] { 60, 50, 101 })
            Assert.Contains((await Soumettre(suite with { Avancement = valeur })).Anomalies, a =>
                a.Titre == "Avancement"
            );
        var archive = await client.GetFromJsonAsync<DiagnosticDto[]>(historique);
        Assert.Equal(10, archive!.Length);
        Assert.Equal(bloque.Anomalies, archive.Single(r => r.Id == bloque.Id).Anomalies);
    }

    [Fact]
    public async Task LeDiagnosticAppliqueEtConserveLeTauxDeRetenueDuContrat()
    {
        var entreprise = NouvelleEntreprise(Guid.NewGuid().ToString());
        await AjouterEntrepriseAsync(entreprise);
        var date = new DateOnly(2026, 12, 14);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BatiPassDbContext>();
            foreach (var type in new[] { TypesDocument.Urssaf, TypesDocument.Decennale })
            {
                db.DocumentsVigilance.Add(
                    new DocumentVigilance
                    {
                        EntrepriseId = entreprise.Id,
                        Type = type,
                        Reference = "TEST",
                        CleStockage = Guid.NewGuid().ToString("N"),
                        DateEmission = date,
                        DateExpiration = date.AddDays(1),
                        StatutValidation = StatutsDocument.Validee,
                    }
                );
            }
            await db.SaveChangesAsync();
        }

        using var client = factory.Client(entreprise.ProprietaireSub);
        var chantier = new ChantierSaisie(
            "Marché à retenue contractuelle",
            "Client",
            "82351094600028",
            "PriveB2B",
            60000,
            true,
            3,
            null,
            null,
            date,
            date.AddDays(30),
            date,
            true,
            true
        );
        using var creation = await client.PostAsJsonAsync("/api/chantiers", chantier);
        Assert.Equal(HttpStatusCode.Created, creation.StatusCode);
        var chantierId = (await creation.Content.ReadFromJsonAsync<ChantierDto>())!.Id;
        var route = $"/api/chantiers/{chantierId:D}";
        var audit = route + "/factures/auditer";
        var saisie = new SituationSaisie(date, 20, 12000, 0, true, 600);

        using var premierEssai = await client.PostAsJsonAsync(audit, saisie);
        var bloque = (await premierEssai.Content.ReadFromJsonAsync<DiagnosticDto>())!;
        Assert.False(bloque.Conforme);
        Assert.Equal(3m, bloque.Contexte.TauxRetenue);
        Assert.Contains(
            "360,00",
            Assert
                .Single(bloque.Anomalies, anomalie => anomalie.Titre == "Retenue de garantie")
                .Correction
        );

        using var modification = await client.PutAsJsonAsync(
            route,
            chantier with
            {
                TauxRetenue = 5,
            }
        );
        Assert.Equal(HttpStatusCode.OK, modification.StatusCode);

        using var secondEssai = await client.PostAsJsonAsync(
            audit,
            saisie with
            {
                MontantRetenue = 600,
            }
        );
        var conforme = (await secondEssai.Content.ReadFromJsonAsync<DiagnosticDto>())!;
        Assert.True(conforme.Conforme);
        Assert.Equal(5m, conforme.Contexte.TauxRetenue);

        var historique = await client.GetFromJsonAsync<DiagnosticDto[]>(route + "/factures");
        Assert.Equal(
            3m,
            Assert.Single(historique!, rapport => rapport.Id == bloque.Id).Contexte.TauxRetenue
        );
        Assert.Equal(
            5m,
            Assert.Single(historique!, rapport => rapport.Id == conforme.Id).Contexte.TauxRetenue
        );
    }

    [Fact]
    public async Task LesClausesConditionnentLesBlocagesEtLesPiecesDeVigilanceRestentDesAlertes()
    {
        var entreprise = NouvelleEntreprise($"clauses-{Guid.NewGuid():N}");
        await AjouterEntrepriseAsync(entreprise);
        using var client = factory.Client(entreprise.ProprietaireSub);
        var aujourdHui = DateOnly.FromDateTime(DateTime.Today);
        var signature = aujourdHui.AddDays(-14);
        var chantier = new ChantierSaisie(
            "Marché sous-traité",
            "Client",
            "82351094600028",
            "PriveB2B",
            4999m,
            true,
            5m,
            null,
            null,
            signature,
            aujourdHui.AddDays(30),
            signature,
            false,
            null,
            true
        );
        using var creation = await client.PostAsJsonAsync("/api/chantiers", chantier);
        var chantierId = (await creation.Content.ReadFromJsonAsync<ChantierDto>())!.Id;
        var route = $"/api/chantiers/{chantierId:D}";
        var audit = route + "/factures/auditer";
        var saisie = new SituationSaisie(aujourdHui, 20, 1000m, 20m, false, null);

        using var sousSeuil = await client.PostAsJsonAsync(audit, saisie);
        var premier = (await sousSeuil.Content.ReadFromJsonAsync<DiagnosticDto>())!;
        Assert.True(premier.Conforme);
        Assert.DoesNotContain(premier.Anomalies, a => a.Titre == "Contrôle URSSAF");
        Assert.Contains(premier.Anomalies, a => a.Titre == "Régime de TVA");
        Assert.Contains(premier.Anomalies, a => a.Titre == "Caution de substitution");
        Assert.Null(premier.Contexte.DateControleVigilance);

        using var modification = await client.PutAsJsonAsync(
            route,
            chantier with
            {
                MontantHt = 5000m,
            }
        );
        Assert.Equal(HttpStatusCode.OK, modification.StatusCode);

        using var seuil = await client.PostAsJsonAsync(audit, saisie with { Avancement = 40 });
        var second = (await seuil.Content.ReadFromJsonAsync<DiagnosticDto>())!;
        Assert.True(second.Conforme);
        Assert.Equal(signature, second.Contexte.DateControleVigilance);
        Assert.Contains(second.Anomalies, a =>
            a.Titre == "Contrôle URSSAF" && a.Severite == "À vérifier"
        );

        using var clauseTva = await client.PutAsJsonAsync(
            route,
            chantier with
            {
                MontantHt = 5000m,
                AutoliquidationRequise = true,
            }
        );
        Assert.Equal(HttpStatusCode.OK, clauseTva.StatusCode);
        using var controleTva = await client.PostAsJsonAsync(
            audit,
            saisie with
            {
                Avancement = 60,
            }
        );
        var dernier = (await controleTva.Content.ReadFromJsonAsync<DiagnosticDto>())!;
        Assert.Contains(dernier.Anomalies, a =>
            a.Titre == "Taux de TVA" && a.Severite == "Bloquante"
        );
        Assert.Contains(dernier.Anomalies, a =>
            a.Titre == "Mention d’autoliquidation" && a.Severite == "Bloquante"
        );
    }

    [Fact]
    public async Task LeMarchePublicAppliqueLaClauseDAutoliquidationEtAvertitPourChorus()
    {
        var entreprise = NouvelleEntreprise($"public-auto-{Guid.NewGuid():N}");
        await AjouterEntrepriseAsync(entreprise);
        using var client = factory.Client(entreprise.ProprietaireSub);
        var aujourdHui = DateOnly.FromDateTime(DateTime.Today);
        var chantier = new ChantierSaisie(
            "Marché public",
            "Client",
            "82351094600028",
            "PublicChorus",
            12000m,
            false,
            0m,
            null,
            null,
            aujourdHui,
            aujourdHui.AddDays(90),
            aujourdHui,
            false,
            true
        );
        using var creation = await client.PostAsJsonAsync("/api/chantiers", chantier);
        var chantierId = (await creation.Content.ReadFromJsonAsync<ChantierDto>())!.Id;
        var audit = $"/api/chantiers/{chantierId:D}/factures/auditer";
        var saisie = new SituationSaisie(aujourdHui, 20, 1000m, 20m, false, null);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.PostAsJsonAsync(audit, saisie with { TauxTva = 101m })).StatusCode
        );
        using var incorrect = await client.PostAsJsonAsync(audit, saisie);
        var bloque = (await incorrect.Content.ReadFromJsonAsync<DiagnosticDto>())!;
        Assert.Contains(bloque.Anomalies, a => a.Titre == "Taux de TVA");
        Assert.Contains(bloque.Anomalies, a => a.Titre == "Mention d’autoliquidation");
        Assert.False(bloque.Conforme);

        using var corrige = await client.PostAsJsonAsync(
            audit,
            saisie with
            {
                TauxTva = 0m,
                MentionAutoliquidation = true,
            }
        );
        var conforme = (await corrige.Content.ReadFromJsonAsync<DiagnosticDto>())!;
        Assert.True(conforme.Conforme);
        Assert.Contains(conforme.Anomalies, a =>
            a.Titre == "Code service" && a.Severite == "À vérifier"
        );
        Assert.DoesNotContain(conforme.Anomalies, a => a.Severite == "Bloquante");
    }

    [Theory]
    [InlineData(31, false, false, false)]
    [InlineData(30, false, false, true)]
    [InlineData(1, false, false, true)]
    [InlineData(1, true, false, false)]
    [InlineData(1, false, true, false)]
    [InlineData(0, false, false, false)]
    public async Task LeRappelSemestrielRespecteLeContratEtLesPieces(
        int jours,
        bool couvert,
        bool termineAvant,
        bool rappel
    )
    {
        var entreprise = NouvelleEntreprise(Guid.NewGuid().ToString());
        await AjouterEntrepriseAsync(entreprise);
        using var client = factory.Client(entreprise.ProprietaireSub);
        var signature = new DateOnly(2024, 8, 31);
        var anniversaire = signature.AddYears(1);
        var contrat = new ChantierSaisie(
            "Travaux",
            "Client",
            "82351094600028",
            "PriveB2B",
            5000,
            false,
            0,
            null,
            null,
            signature,
            termineAvant ? anniversaire.AddDays(-1) : null,
            null,
            false,
            false
        );
        using var creation = await client.PostAsJsonAsync("/api/chantiers", contrat);
        creation.EnsureSuccessStatusCode();
        var id = (await creation.Content.ReadFromJsonAsync<ChantierDto>())!.Id;
        if (couvert)
        {
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<BatiPassDbContext>();
            db.DocumentsVigilance.Add(
                new DocumentVigilance
                {
                    EntrepriseId = entreprise.Id,
                    Type = TypesDocument.Urssaf,
                    Reference = "TEST",
                    CleStockage = Guid.NewGuid().ToString(),
                    DateEmission = anniversaire.AddDays(-10),
                    DateExpiration = anniversaire,
                    StatutValidation = StatutsDocument.Validee,
                }
            );
            await db.SaveChangesAsync();
        }
        var route = $"/api/chantiers/{id}/factures";
        using var reponse = await client.PostAsJsonAsync(
            route + "/auditer",
            new SituationSaisie(anniversaire.AddDays(-jours), 20, 1000, 20, false, null)
        );
        reponse.EnsureSuccessStatusCode();
        var rapport = Assert.Single((await client.GetFromJsonAsync<DiagnosticDto[]>(route))!);
        Assert.True(rapport.Conforme);
        Assert.Equal(
            jours == 0 ? anniversaire : signature.AddMonths(6),
            rapport.Contexte.DateControleVigilance
        );
        Assert.Equal(
            rappel,
            rapport.Anomalies.Any(a =>
                a.Severite == "Attention" && a.Correction.Contains("31/08/2025")
            )
        );
    }

    private static readonly byte[] Pdf = Encoding.ASCII.GetBytes("%PDF-1.4\n");

    private static MultipartFormDataContent Formulaire(
        string type,
        string reference,
        byte[]? fichier = null,
        DateOnly? dateEmission = null,
        DateOnly? dateExpiration = null
    )
    {
        var content = new MultipartFormDataContent();
        content.Add(new StringContent(type), "Type");
        content.Add(new StringContent(reference), "Reference");
        content.Add(
            new StringContent((dateEmission ?? new DateOnly(2026, 12, 1)).ToString("yyyy-MM-dd")),
            "DateEmission"
        );
        content.Add(
            new StringContent((dateExpiration ?? new DateOnly(2027, 12, 1)).ToString("yyyy-MM-dd")),
            "DateExpiration"
        );
        var file = new ByteArrayContent(fichier ?? Pdf);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        content.Add(file, "Fichier", "piece.pdf");
        return content;
    }

    private async Task AjouterEntrepriseAsync(Entreprise entreprise)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BatiPassDbContext>();
        db.Entreprises.Add(entreprise);
        await db.SaveChangesAsync();
    }

    private static Entreprise NouvelleEntreprise(string sub) =>
        new()
        {
            Id = Guid.NewGuid(),
            ProprietaireSub = sub,
            RaisonSociale = sub,
            Siret = "91482035200013",
            Metier = "",
            EmailContact = "",
        };

    private sealed record DepotReponse(Guid Id, string StatutValidation);
}
