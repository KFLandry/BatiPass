# BatiPass — reprise de session

**I8 — livraison publique vérifiée** — Les commits be2cb55 (application) et c2be629 (recette) sont publiés sur [main](https://github.com/KFLandry/BatiPass). La révision récupérée depuis GitHub correspond au clone testé avec pour seule différence le journal. Le [workflow Ubuntu de c2be629](https://github.com/KFLandry/BatiPass/actions/runs/50539263735) a réussi, restauration, compilation, formatage et tests compris. Aucun nouveau service permanent. L’installation sur une autre machine reste à confirmer. Prochaine étape éventuelle, reproduire la redirection lors d’une session prolongée.

**I8 — recette du commit be2cb55** — Clone Git local neuf. Outils et dépendances restaurés, build Release sans avertissement, 64 tests réussis, CSharpier sur 53 fichiers, modèle EF synchronisé. API et Web du clone lancés puis arrêtés sur des ports distincts sans nouvelle base. Accueil, simulateur et règles en HTTP 200, chantiers anonymes en 401. Sur Aspire principal, Chrome confirme la synthèse de Camille et les refus croisés avec Inès (403). Aucun changement de données. Le test du clone réutilise le poste et ses outils. Contrôler le résultat GitHub Actions de la dernière révision publiée avant remise.

**I8 — préparation de livraison** — Huit PDF fictifs examinés par extraction de texte et contrôle des métadonnées. Aucun auteur ni fichier intégré détecté. Chemin local anonymisé, guide de premier lancement et scénario de diagnostic actualisés. Aucune instance lancée à cette étape. Reste à tester la révision sur un clone propre et vérifier son workflow distant.

**Audit de remise du 19 décembre** — Voir [le rapport](docs/audit-remise.md). Le dépôt GitHub est public et sa CI réussie concerne le commit 5dadb91 du 14 décembre, sans la base ni les routes métier privées. Avant audit, 23 fichiers modifiés et 68 nouveaux hors index. Contrôles locaux du workflow réussis, build Release sans avertissement, 53 fichiers contrôlés, 64 tests réussis et modèle EF synchronisé. Recherche ciblée de secrets textuels sans résultat suspect, PDF et métadonnées à revoir. Aucun service lancé, aucun commit ni publication pendant cet audit. Suite prioritaire, préparer la remise complète après revue des pièces et du README puis vérifier la CI du commit effectivement publié et le démarrage depuis un clone propre.

**Reprise — niveau Attention** — Contrôle des services Aspire avant modification, quatre ressources saines. Préavis URSSAF non bloquant à 30 jours et regroupement des corrections par sévérité ajoutés. Compilation Release propre, 64 tests réussis, 53 fichiers contrôlés. API et Web principaux reconstruits et sains. Chrome avec Camille en lecture seule sur Les Tilleuls, 40 %, 24 000 € HT et trois corrections regroupées. Préavis testé par API uniquement. Prochaine étape, examiner la redirection intermittente et vérifier la remise.

**I6.2 — Règles contractuelles implémentées.** L’audit distingue les blocages des points « À vérifier ». L’autoliquidation et l’assurance décennale dépendent des clauses, la vigilance URSSAF du seuil de 5 000 € HT et des échéances à la signature puis tous les six mois; une caution remplace le calcul de retenue. Chorus, identité et pièces non confirmées restent des vérifications. Le contexte contractuel est historisé par situation. Le simulateur public garde son comportement pédagogique.

**I7 — Synthèse préparatoire implémentée.** Nouvelle route privée et cloisonnée, page `/chantiers/{id}/synthese` avec identité, chantier et état des quatre types de pièces, plus mise en page d’impression. Le document précise qu’il ne s’agit pas du DC4 officiel.

**Vérifications antérieures** — 57 tests Release réussis; `dotnet csharpier check .` a contrôlé 53 fichiers; EF ne détectait aucune modification de modèle en attente. L’API a appliqué `20261219162350_ContexteContractuelAudit` au démarrage, confirmé par ses journaux. L’API et le Web étaient sains; HTTP santé API 200 et route de synthèse anonyme 302. Les tests utilisent EF InMemory.

**Reprise du 19 décembre** — La checklist I7 distingue le test API d’isolation et la vérification d’impression. Le texte précise que la synthèse préparatoire n’est pas le formulaire DC4 officiel.

**Recette I7 du 19 décembre au soir** — Chrome connecté a généré un PDF de synthèse de trois pages; les pages ont été examinées, sans menus ni boutons. L’aperçu interactif n’a pas été ouvert. Dans le navigateur, Nabil ne peut afficher la synthèse de Camille. Une copie isolée avec volumes PostgreSQL et Keycloak neufs et stockage documentaire distinct a permis de rejouer le simulateur, le renouvellement et la validation URSSAF, les diagnostics privé et public, les corrections et la synthèse. La configuration Keycloak et les adresses de retour ont été adaptées aux ports isolés : ce n’est pas un test sur un nouveau poste. Le double SIRET et les droits des deux rôles ont aussi été vérifiés.

**Corrections et limites** — La page de refus d’accès utilise désormais un message générique; les références Chorus vides affichent « À compléter » et une synthèse inaccessible ne signale plus une panne temporaire. Ces changements ont été vérifiés dans la copie isolée : 15 tests Web réussis, formatage C# vérifié. Ils ont depuis été chargés dans l’instance principale. Lors de la recette, une soumission de correction a redirigé vers la fiche entreprise sans enregistrer; elle a réussi après un nouvel envoi. L’expiration de session est une piste, non confirmée. L’inscription autonome reste désactivée; la synthèse n’inclut ni les PDF ni l’envoi à Chorus. Les priorités métier provisoires figurent dans `docs/conformite-btp.md` et nécessitent une validation professionnelle.

**Services et suite** — L’AppHost principal tourne toujours sur https://localhost:7240; l’AppHost et le navigateur de recette isolés ont été arrêtés. Les fichiers temporaires ont été supprimés; les volumes Docker isolés `batipass-fresh-aba7146a-postgres` et `batipass-fresh-aba7146a-keycloak` sont conservés. Les données existantes n’ont pas été effacées. Prochaine étape : examiner la redirection lors de la soumission et faire valider les priorités métier; recharger le Web principal pour y voir les corrections. Le CLI Aspire utilise le SDK local `%USERPROFILE%\.dotnet\dotnet.exe` avec `PATH`, `DOTNET_ROOT` et `DOTNET_ROOT_X64` adaptés.

## Historique avant I6.2

**Retour utilisateur du 19 décembre après I6** — Fiche chantier simplifiée. Avancement et total HT des situations conformes en tête, corrections du dernier essai et accès aux justificatifs, puis formulaire et historique replié par pourcentage. Web reconstruit sous Aspire et sain. Compilation Release sans avertissement, 50 tests réussis. Chrome avec Camille sur Les Tilleuls en lecture seule, 40 % et 24 000 € HT conformes, 60 % à corriger, neuf essais répartis en trois groupes. Ouverture du détail et largeurs 1366 et 390 px vérifiées. Regroupement visuel uniquement, tous les rapports restent chargés. Prochaine étape proposée, adapter les règles au contrat selon la revue métier.

**I6 livrée le 19 décembre 2026.** Les six familles de contrôles sont disponibles depuis la fiche chantier. L’API enregistre les situations et anomalies et conserve uniquement la dernière situation conforme comme référence d’avancement. Le formulaire de correction reprend les valeurs bloquées. Correction du nom dans les formulaires de chantier et du HTTP 400 lors d’une approbation sans motif par Inès.

**Services et contrôles** — API et Web reconstruits sous Aspire et sains. Keycloak et PostgreSQL sont restés actifs. Quatre migrations appliquées dont AuditSituations, modèle EF synchronisé. 50 tests Release réussis sur les deux marchés, dont refus de lecture et d’écriture interentreprises, saisie invalide sans écriture et contrôle des bornes de validité. CSharpier a contrôlé 51 fichiers.

**Démonstration Chrome** — Camille a déposé le PDF 02. Inès a confirmé la validation après correction du formulaire. PostgreSQL confirme les deux attestations validées. Sur /chantiers/6b78e959-d434-49ba-9ef8-8124dd1019fb, cinq essais de démonstration sont conservés. Deux blocages préliminaires (URSSAF à 20 %, retenue à 40 %), puis 20 % conforme, 40 % bloqué avec 500 € et 40 % conforme avec 600 € sur 12 000 € HT. Rechargement et largeur de 390 px vérifiés. Pour continuer, dépasser 40 % ou créer un nouveau chantier.

**Limites** — Parcours public Chorus testé par API uniquement. Le contrôle utilise les dates et statuts déclarés. Les PDF fictifs de K.M. ÉLECTRICITÉ restent associés à Camille dont la fiche a une identité distincte. La règle pédagogique de retenue reste fixée à 5 % comme dans le simulateur, même si le chantier permet de saisir un autre taux. Le profil Chrome habituel reste à vérifier pour le 431.

**Revue du 19 décembre** — [Recherche sur la sous-traitance BTP et tests manuels](docs/conformite-btp.md). Sources officielles françaises consultées et comparées à I6. Documentation seule, aucun changement des règles, aucun service lancé ni test applicatif rejoué pendant la revue. Les clauses des contrats réels restent à confirmer. Suite proposée avant I7, rendre les règles conditionnelles en commençant par la retenue et les justificatifs.

## Historique de la reprise avant I6

**Reprise du 19 décembre 2026 après I3 à I5.** L’API et le Web ont été reconstruits puis relancés sous Aspire. PostgreSQL et Keycloak sont restés actifs. Les trois migrations sont présentes, EF ne détecte aucun changement en attente. 48 tests Release réussis, 47 fichiers contrôlés par CSharpier.

**Vérifications Chrome** — Camille et Nabil arrivent sur la fiche. Inès arrive maintenant sur la validation (200), avec refus 403 sur les pages sous-traitant. Les deux sous-traitants reçoivent 403 sur la validation. Le coffre de Camille était vide. Initialisation en développement depuis les données locales de démonstration, uniquement pour la fiche initiale vide de Camille. Les quatre PDF téléchargés sont identiques aux originaux. Nabil voit zéro pièce et reçoit 404 en demandant un PDF de Camille. Déconnexion et retour au formulaire Keycloak vérifiés pour les trois comptes. Les modifications de chantier et décisions de validation ont été testées en mémoire uniquement lors de cette reprise.

**HTTP 431** — Six ouvertures anonymes ont abouti sans reproduire le 431. En développement, le ticket contenant les jetons reste désormais en mémoire serveur avec une durée bornée. Les anciens cookies de session invalides sont retirés au lancement de la connexion. Le profil Chrome habituel de l’utilisateur reste à vérifier.



## Historique
**État courant — Itérations 3, 4 et 5 implémentées et migrations appliquées à PostgreSQL Aspire.** Le coffre permet le dépôt, le renouvellement et l’accès privé aux PDF; l’administration permet de consulter et décider; les chantiers sont cloisonnés par entreprise et modifiables. Les journaux du démarrage API confirment l’application des migrations `20261219112631_AddDocumentsVigilance` et `20261219114955_CompleteDocumentsAndChantiers`.

**Vérifications de cette étape** — `dotnet test tests/BatiPass.Tests/BatiPass.Tests.csproj -c Release --no-restore` : 46 tests réussis. `dotnet build src/ApiService/BatiPass.ApiService.csproj -c Release --no-restore` : réussite, 0 avertissement et 0 erreur. Les reconstructions Aspire Debug de l’API et du Web ont réussi sans avertissement ni erreur. `dotnet csharpier check .` : 45 fichiers contrôlés. `dotnet ef migrations has-pending-model-changes --no-build --project src/ApiService --startup-project src/ApiService` : aucune modification de modèle en attente. `dotnet ef migrations script --idempotent --no-build --project src/ApiService --startup-project src/ApiService --output "$env:TEMP\BatiPass-idempotent.sql"` : génération réussie; script temporaire supprimé. L’exécution initiale d’EF avec reconstruction a échoué sans détail; la compilation API séparée puis la vérification EF sans reconstruction ont réussi. Vérification HTTP locale : accueil et santé API 200; les trois pages privées redirigent anonymement vers la connexion (302).

**Services et limites** — L’instance Aspire préexistante avait PostgreSQL, Keycloak, API et Web sains. Les ressources API et Web ont été reconstruites/redémarrées pour charger les changements; PostgreSQL et Keycloak n’ont pas été redémarrés. Toutes les ressources étaient `Running`/`Healthy` après coup. Les tests utilisent EF Core InMemory; les rôles réels et les parcours utilisateur complets n’ont pas été rejoués dans un navigateur.

**19 décembre 2026 · I2.7 et I3.1 validées.** La table des entreprises, écrite le 14 décembre, a été relue après redémarrage le 19 décembre. PostgreSQL contenait alors la migration `20261214114800_InitialEntreprise`, une fiche pour Camille et aucune pour Nabil.

**I3.2 — Métadonnées des justificatifs.** Modèle EF Core relié à l’entreprise, index sur la clé privée de stockage et migration `20261219112631_AddDocumentsVigilance`. `GET /api/documents` ne renvoie que les pièces de l’entreprise identifiée par le `sub` du JWT; la réponse est privée et non mise en cache. L’API prépare le répertoire `DocumentStorage:RootPath`, par défaut dans les données utilisateur locales, hors du Web. À cette étape, les opérations I3.3–I3.5, I4 et I5 ont ensuite été implémentées; l’état des migrations et les vérifications courantes sont récapitulés en tête de ce fichier.

**Services actifs** — Rancher Desktop sur WSL 2, AppHost Aspire, PostgreSQL, Keycloak, API et Web. Après reconstruction de l’API et du Web, les ressources sont restées `Healthy`. [Accueil](https://localhost:7240/) · [Découverte Keycloak](https://localhost:8090/realms/batipass/.well-known/openid-configuration).

**Essayer Camille sur ce poste** — Double-cliquer sur [Connexion-Demo.cmd](Connexion-Demo.cmd), choisir **1**, puis **O** pour afficher le mot de passe dans une fenêtre locale ou **N** pour continuer. Dans le navigateur, taper `camille` au clavier et coller le mot de passe avec Ctrl+V. Le lanceur ouvre [la connexion Web](https://localhost:7240/connexion). Vider ensuite le presse-papiers.

**I2.5 — Mon entreprise**. Le Web transmet le jeton côté serveur à `GET /api/entreprise/moi`. L’API vérifie le JWT, le rôle et le propriétaire puis interroge PostgreSQL. Blazor attend la réponse avant d’afficher la fiche ou la première visite.

Après recompilation des ressources API et Web dans Aspire, vérification des sessions réelles par HTTP. Camille voit sa fiche (200), Nabil voit la première visite (404 API et 200 Web), Inès est refusée par le Web (403). API anonyme 401 et règles publiques 200. Tests Release réussis (24/24), dont les trois états de la fiche avec réponse différée simulée. Formatage CSharpier vérifié.

**I2.6 — Création et modification**. Sur `/coffre-fort`, deux champs suffisent pour identifier l’entreprise sur les pièces. La raison sociale et le SIRET sont enregistrés via `PUT /api/entreprise/moi`. Le serveur détermine le propriétaire par le jeton. L’API retire les espaces du SIRET, contrôle ses 14 chiffres et sa clé de Luhn et traite les conflits d’unicité. Les valeurs existantes de métier et de contact sont préservées.

L’API et le Web ont été recompilés et relancés dans Aspire. Contrôles effectués par le formulaire Web sur le compte de démonstration de Nabil. Numéro invalide et doublon refusés avec conservation de la saisie, création avec le SIRET espacé des PDF, modification et relecture depuis une nouvelle session. Fiche de Camille inchangée. Seule la fiche temporaire du test a été supprimée pour laisser Nabil en première visite. 32 tests Release réussis et 29 fichiers contrôlés par CSharpier.

**Jeu d’essai** — Les huit PDF et le [fichier de démonstration](docs/00_donnees_seeder_demo.json) du dossier `docs` ont été consultés en lecture seule. Utiliser K.M. ÉLECTRICITÉ SARL, SIRET `914 820 352 00013`. Les attestations 01 et 02 serviront au renouvellement en I3 et les factures 06 et 07 à la correction. Les dates du scénario sont calées sur le 14 décembre 2026.

**I2.7 et I3.1** — Connexion réelle de Camille dans Chrome isolé et vérification de la fiche, du formulaire, du menu, des filtres et du détail URSSAF à 1366, 390 et 320 px. Correction du volet mobile qui restait ouvert après navigation. Aucun débordement horizontal constaté. Simulateur public testé avec la retenue attendue de 600 €. Les formats mobiles ont été simulés dans Chrome sur ordinateur.

**Essai du coffre** — [Mes justificatifs](https://localhost:7240/coffre-fort/documents) reprend le scénario du 14 décembre 2026 pour les sous-traitants. L’aperçu est commun et ne contient aucun fichier privé. Le filtre « À renouveler » affiche l’URSSAF expirée et la décennale à 17 jours de l’échéance. Le Kbis et la CIBTP sont valides.

**Suite** — Rejouer les parcours complets sous-traitant et contrôleur avec les comptes de démonstration dans le navigateur. Les routes ont été testées en anonyme, mais les sessions réelles et les formulaires authentifiés ne l’ont pas été dans cette étape.

Le redémarrage complet par le lanceur a conservé la fiche et toutes les valeurs de la table des entreprises (empreintes identiques avant et après). Le premier contrôle du lanceur a signalé un échec transitoire de PostgreSQL, puis Aspire a confirmé le démarrage. Ajout d’une seconde attente bornée. Les 36 tests Release sont passés, dont trois tests d’intégration de l’API avec JWT signés de test et EF Core en mémoire, et un test des droits et filtres de la page justificatifs. CSharpier a contrôlé 30 fichiers.


### Accès techniques Docker

[Acces-Docker.cmd](Acces-Docker.cmd) affiche localement les deux accès techniques de l’AppHost. Voir [COMPTES-TEST.md](COMPTES-TEST.md) pour le démarrage et le chargement des variables Compose. Accès vérifiés sur les services Aspire existants par requête PostgreSQL sur la base batipass et connexion à la console via le domaine master de Keycloak. Configuration Compose validée avec `docker compose config --quiet`. Seuls les volumes Aspire étaient présents. Aucun nouveau conteneur lancé. Les cinq boutons ont été contrôlés en mémoire avec des données fictives. Le démarrage réel via Compose reste à vérifier séparément.

### Comptes de test

[Note de reprise](COMPTES-TEST.md) · [Afficher les trois comptes sur ce poste](Comptes-Test.cmd). Le choix 4 de Connexion-Demo.cmd ouvre aussi cette fenêtre. Les comptes camille et nabil sont sous-traitants, ines est contrôleuse. Le démarrage via Aspire réutilise la configuration enregistrée.

Le script Windows vérifie la copie par relecture et propose une sélection manuelle. Test en mémoire des trois boutons avec valeurs fictives sous Windows PowerShell 5.1. Le contrôle automatique a bloqué les essais sur le presse-papiers réel. Le collage dans le navigateur reste à confirmer. Aucun service supplémentaire lancé pour cette étape.

## Redémarrer sur ce poste Windows

Double-cliquer sur [Demarrer-BatiPass.cmd](Demarrer-BatiPass.cmd). Le [script PowerShell](scripts/BatiPass.ps1) sélectionne le SDK du profil, démarre au besoin Rancher Desktop sur WSL 2 et Aspire, vérifie les quatre services, puis ouvre le Web. [Arreter-BatiPass.cmd](Arreter-BatiPass.cmd) cible uniquement cet AppHost et conserve les volumes. Utiliser Compose séparément.

Contrôle du lanceur réel depuis un autre répertoire avec `-NoBrowser` sur l’instance active. Les quatre ressources étaient saines. L’accueil, le formulaire Keycloak, la découverte du realm et les règles publiques ont répondu 200. Arrêt et redémarrage Aspire effectués. Reprise d’une ressource isolée simulée. L’ouverture automatique du navigateur reste à vérifier visuellement.

#### Commandes manuelles de secours

Ouvrir Rancher Desktop (moteur Moby sur WSL 2). Une fois Docker disponible, utiliser PowerShell à la racine du dépôt. Le runtime ASP.NET Core 10 de ce poste se trouve dans le profil utilisateur.

```powershell
$env:DOTNET_ROOT="$env:USERPROFILE\.dotnet"
$env:DOTNET_ROOT_X64=$env:DOTNET_ROOT
$env:PATH="$env:DOTNET_ROOT;$env:PATH"
aspire start --non-interactive --apphost src/AppHost/BatiPass.AppHost.csproj
aspire wait web --non-interactive --apphost src/AppHost/BatiPass.AppHost.csproj --timeout 300
```

### Autre mode de lancement Windows avec Keycloak Java, uniquement quand Aspire est arrêté

```powershell
Get-NetTCPConnection -State Listen -LocalPort 8090,5376,5062,7240 -ErrorAction SilentlyContinue
```

Démarrer seulement les services manquants, chacun dans un terminal séparé. Sur ce poste, exécuter `$env:PATH="$env:USERPROFILE\.dotnet;$env:PATH"` dans chacun pour sélectionner le SDK 10.0.401.

| Service | Commande | Vérification |
| --- | --- | --- |
| Keycloak local 26.6.4 | `./scripts/Start-Keycloak.ps1` | [Découverte du realm](http://localhost:8090/realms/batipass/.well-known/openid-configuration) |
| API | `dotnet run --project src/ApiService --launch-profile http` | [Santé](http://localhost:5376/health) |
| Web | `dotnet run --project src/Web --launch-profile https` | [Accueil](https://localhost:7240/) et [espace sous-traitant](https://localhost:7240/coffre-fort) |

Démarrer Keycloak avant le Web lors du premier lancement pour configurer le secret client. Attendre la disponibilité du document de découverte. Arrêt manuel par Ctrl+C dans le terminal concerné. Sur ce poste, le runtime Java vient de Rider. Les données Keycloak sont dans `%LOCALAPPDATA%\BatiPass\keycloak-26.6.4\data`. Conserver ce dossier et `%LOCALAPPDATA%\BatiPass\comptes.xml` ensemble.

- Pour essayer la connexion, lancer `./scripts/Start-Keycloak.ps1 -CopyPassword camille`, puis coller le mot de passe dans le formulaire avec le nom `camille`. Effacer ensuite le presse-papiers. Même procédure pour `nabil` et `ines`. Le script utilise le compte Windows courant pour déchiffrer ses identifiants locaux.
- Camille et Nabil ont le rôle `SousTraitant`. Inès a uniquement `AdminConformite`. Le refus 403 sur la fiche pour Inès est attendu. Son écran est disponible sur `/admin/validation`. L’aperçu public `/apercu/entreprise` a été retiré.
- Le serveur local est une installation Java persistante liée à la boucle locale. Il n’apparaît donc pas dans Docker. [AppHost.cs](src/AppHost/AppHost.cs) décrit l’orchestration Aspire. [compose.yaml](compose.yaml) déclare PostgreSQL 18.3 et Keycloak 26.6 avec des volumes distincts de ceux d’Aspire. Ne lancer qu’un mode à la fois sur 8090. Les données et secrets sont distincts. Voir le [README](README.md) pour basculer.

### Incident de connexion sur le poste Windows

Le nom de connexion de Camille avait été saisi dans les deux champs. Le script génère un mot de passe distinct. La copie a été vérifiée en mémoire avec Windows PowerShell 5.1 et PowerShell 7.6.11. Le menu du lanceur a été testé précédemment avec ouverture du navigateur simulée.

Le 19 décembre, les trois profils du volume Keycloak Aspire étaient vierges avec une obligation de changement de mot de passe. Ils ont été initialisés avec les valeurs du compte Windows courant protégées dans `comptes.xml`. Les paramètres `Authentication:Authority` et `Authentication:ClientSecret` du Web sont configurés pour Aspire dans les secrets utilisateur .NET. Pour revenir au serveur Java local, retirer ces deux paramètres Aspire et conserver `Authentication:LocalClientSecret`.

Connexion réelle par requêtes HTTP en sessions distinctes via le Web et le retour OIDC. Camille et Nabil obtiennent 200 sur `/coffre-fort`, Inès obtient 403 sur `/acces-refuse` comme prévu. Le collage manuel dans le navigateur reste à confirmer par l’utilisateur.

## État du code

- I1 — Accueil, simulateur, référentiel public, audit en mémoire et workflow GitHub Actions. L’interface en français reste épurée, mobile et ordinateur, avec Blazor, Manrope, orange et bleu nuit.
- I2.1 et I2.2 — Espace entreprise, formulaire temporaire et [import du realm](src/AppHost/Keycloak/batipass-realm.json). Les identifiants Keycloak stables serviront à associer la fiche au `sub`.
- I2.3 — [Session Web](src/Web/Authentification.cs), cookie HTTPS, OIDC avec PKCE, contrôle de rôle, déconnexion POST avec protection antifalsification et retour vers l’accueil. Les secrets locaux ne sont pas versionnés.
- Les changements des itérations sont dans l’arbre de travail, sans commit ni push de l’assistant. Vérifier `git status -sb`, y compris les fichiers non suivis.

## Vérifications et limites

- I2.4 : `dotnet test BatiPass.sln -c Release` réussi (21 tests), contrôle `dotnet csharpier check .` réussi, et script SQL idempotent de migration généré et inspecté hors ligne.
- Après redémarrage de Keycloak et du Web, la découverte répond, le Web renvoie 200 et la sonde API indique Healthy. Les trois profils ont été revérifiés après redémarrage.
- Vérification de reprise du 14 décembre 2026 : découverte Keycloak 200, API `/health` 200 (Healthy), accueil Web 200 et `/coffre-fort` 302 vers la connexion.

- Connexions réelles via le Web pour les trois comptes, vérification des droits, déconnexion locale et Keycloak, nouvelle demande d’identifiants. Le parcours de Camille a également été essayé dans Chrome.
- I2.4 remplace SQL Server par PostgreSQL dans Aspire et ajoute le contexte EF Core, la migration initiale, les index uniques et une fiche de démonstration pour Camille. Contrôle du 19 décembre par lecture SQL du volume existant avant démarrage de l’API. I2.5 relie la fiche affichée à `GET /api/entreprise/moi`.
- Compose validé avec les commandes de configuration et la liste des images. Aspire gère les conteneurs actuellement lancés. Démarrage via Compose et CI distante à vérifier.

## Repères pour la suite

[Feuille de route](docs/iterations.md) · [Consignes locales](../dotnet-course/consignes-projet.md) · [TP](../dotnet-course/tp-aspire/README.md) · [Analyse produit](https://docs.google.com/document/d/15yNAdV_soHazSZ08-9krREqeJP3--ZRdoXBggqOvFWQ/edit?usp=sharing).

Présenter des étapes courtes et démontrables. L’utilisateur veut essayer chaque étape avant de poursuivre. Remise prévue le 21 décembre 2026. Mettre à jour ce fichier à chaque étape, sans y exposer de secrets.
