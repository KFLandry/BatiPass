# BatiPass

*Le passeport administratif des sous-traitants BTP*

BatiPass s’adresse aux petites entreprises du bâtiment qui facturent des travaux en sous-traitance. Une attestation expirée ou une situation de travaux incohérente peut retarder un paiement. Le MVP aidera le sous-traitant à repérer la cause du blocage, à corriger son dossier et à préparer son envoi au client.

## État du projet

Le socle comprend une page d’accueil Blazor, une API avec sondes de santé en développement, un AppHost Aspire, un realm Keycloak avec deux rôles et un test de cohérence entre le realm et les constantes C#. Les sections métier ci-dessous décrivent le MVP prévu. Les migrations, les écrans métier, la connexion utilisateur, les contrôles d’accès et la CI font partie des prochaines livraisons.

## Démarrage local

Installer le SDK .NET 10.0.401 (ou un correctif 10.0.4xx ultérieur), disposer d’un moteur Docker compatible avec les conteneurs Linux et le démarrer. Depuis la racine du dépôt, vérifier que `dotnet --version` sélectionne le SDK demandé par `global.json`. Sous Windows, si le SDK est installé dans le profil utilisateur, placer `%USERPROFILE%\.dotnet` en tête du PATH.

```sh
dotnet dev-certs https --trust
dotnet restore BatiPass.sln
dotnet run --project src/AppHost
```

Ouvrir le lien du dashboard Aspire affiché dans le terminal, puis l’URL de la ressource `web`. L’AppHost démarre SQL Server avec un volume persistant, prépare la base `batipass`, lance Keycloak sur le port 8090 et importe le realm `batipass` au premier démarrage. L’API attend ces deux ressources, puis le front démarre. Les profils de lancement définissent les ports locaux.

Aspire gère les paramètres de mot de passe de développement. Pour fournir vos propres valeurs avant le premier démarrage, définir localement les secrets `Parameters:sql-password` et `Parameters:keycloak-password` sur le projet `src/AppHost` avec `dotnet user-secrets set`. Conserver les mêmes valeurs pour les volumes réutilisés. Le realm définit les rôles `SousTraitant` et `AdminConformite`. L’import initial ne contient aucun compte de démonstration. La mise en place des clients OIDC et des comptes locaux accompagnera les parcours authentifiés.

### Démarrage manuel hors Docker

Le socle permet déjà de vérifier l’accueil et la santé de l’API sans conteneurs. Dans deux terminaux à la racine, lancer respectivement `dotnet run --project src/ApiService --launch-profile http` et `dotnet run --project src/Web --launch-profile http`. Ouvrir `http://localhost:5376/health` et `http://localhost:5062/`.

Pour préparer les futures fonctionnalités persistées et authentifiées, créer une base `batipass` sur SQL Server local ou LocalDB. Fournir sa chaîne via la variable d’environnement `ConnectionStrings__batipass` du processus API. Pour Keycloak standalone, copier `src/AppHost/Keycloak/batipass-realm.json` dans le dossier `data/import` de la distribution. Sous Windows, lancer `bin\kc.bat start-dev --http-port=8090 --import-realm`. L’autorité locale du realm est `http://localhost:8090/realms/batipass`.

## Architecture

| Projet | Responsabilité |
| --- | --- |
| AppHost | Orchestration locale de SQL Server, Keycloak, ApiService et Web. |
| ServiceDefaults | Découverte de services, résilience HTTP, OpenTelemetry et sondes de santé. |
| ApiService | API ASP.NET Core. Le MVP y placera AppDbContext, FluentValidation et les services de vigilance, d’audit et de synthèse. |
| Web | Interface Blazor. MudBlazor et les clients HTTP typés avec transmission du jeton sont prévus pour les écrans métier. |
| Shared | Constantes de rôles communes. Accueillera les DTO et énumérations des contrats REST. |
| BatiPass.Tests | Tests xUnit du socle, puis tests unitaires des règles et tests d’intégration de l’API. |

## Parcours du MVP

| Accès | Pages et actions prévues |
| --- | --- |
| Visiteur | Accueil `/`, référentiel public et simulateur `/simulateur` avec audit en mémoire. |
| SousTraitant | Fiche de sa propre entreprise et coffre `/coffre-fort` pour déposer ou renouveler une pièce. Suivi temporel (valide, échéance à moins de 30 jours, expirée) indépendant de la décision du contrôleur (en attente, validée, refusée). |
| SousTraitant | Création et liste des chantiers sur `/chantiers`. Depuis `/chantiers/{id}`, soumission d’une situation, consultation des anomalies et impression de la synthèse entreprise, pièces validées et chantier, de type DC4. |
| AdminConformite | File multi-entreprises sur `/admin/validation`, repérage des dossiers à risque, validation ou refus motivé des pièces. |

Le contrôle repose sur des données saisies et des règles déterministes. L’OCR et l’envoi à une plateforme de facturation sont hors périmètre.

## Données prévues

| Table | Données et relations |
| --- | --- |
| Entreprises | Raison sociale, SIRET unique, métier, contact et propriétaire identifié par le `sub` Keycloak. Une entreprise possède plusieurs pièces et chantiers. |
| DocumentsVigilance | Type (URSSAF, Kbis, décennale, CIBTP), référence, fichier, dates, décision et motif de refus. Chaque pièce appartient à une entreprise. |
| Chantiers | Client et SIRET, marché privé ou public, montant HT, paramètres Chorus et retenue de garantie. Chaque chantier appartient à une entreprise. |
| FacturesSituations | Numéro, date, avancement cumulé, montants, TVA, mention d’autoliquidation et verdict. Chaque situation concerne un chantier. |
| AnomaliesAudit | Règle, sévérité, explication et action corrective. Chaque anomalie concerne une situation auditée. |

EF Core gérera le schéma par migrations. Un jeu de données de développement illustrera deux entreprises, des pièces valides ou expirées, des chantiers privés et publics et des factures exemples.

## Contrat REST prévu

| Accès | Méthodes et routes | Fonction |
| --- | --- | --- |
| Public | `GET /api/public/regles`, `POST /api/public/simuler-facture` | Consulter les règles et simuler une facture sans sauvegarde. |
| SousTraitant | `GET`, `PUT /api/entreprise/moi` | Lire et modifier sa fiche entreprise. |
| SousTraitant | `GET`, `POST /api/documents` | Lister les pièces et déposer une pièce en attente. |
| SousTraitant | `GET`, `POST /api/chantiers` | Lister et créer ses chantiers. |
| SousTraitant | `POST /api/chantiers/{id}/factures/auditer` | Enregistrer la situation et son rapport d’audit. |
| SousTraitant | `GET /api/chantiers/{id}/synthese` | Préparer la synthèse imprimable. |
| AdminConformite | `GET /api/admin/dossiers`, `PATCH /api/admin/documents/{id}/decision` | Suivre les dossiers et rendre une décision. |

L’API vérifiera l’émetteur, l’audience et les rôles du JWT. Chaque opération du sous-traitant sera limitée à l’entreprise associée à son `sub`. Les erreurs de saisie seront renvoyées au format ProblemDetails (HTTP 400).

## Règles d’audit prévues

Ces contrôles décrivent les hypothèses du MVP académique.

| Contrôle | Résultat attendu |
| --- | --- |
| Vigilance | Vérifier que les pièces URSSAF et décennale sont validées et couvrent la date de facturation. |
| Autoliquidation | Pour le scénario privé B2B du MVP, contrôler le taux de TVA à 0 % et la présence de la mention. |
| Chorus | Pour le scénario public, contrôler le code service et le numéro d’engagement du chantier. |
| Avancement | Vérifier une progression strictement supérieure à la précédente, dans la limite de 100 %. |
| Retenue de garantie | Lorsque la retenue est activée dans le scénario, comparer son montant à 5 % du HT facturé. |
| SIRET | Contrôler les 14 chiffres et la clé de Luhn localement. Un enrichissement par l’annuaire public reste optionnel. |

## Vérifications et intégration continue

```sh
dotnet build BatiPass.sln -c Release --no-restore
dotnet test BatiPass.sln -c Release --no-build
```

Le test initial vérifie que le realm importé contient les deux rôles attendus. La suite métier couvrira les seuils d’expiration, les six règles d’audit, le refus motivé et le cloisonnement entre entreprises. Le workflow GitHub Actions prévu pour les push et pull requests vers `main` exécutera restauration, compilation Release, contrôle de formatage CSharpier et tests.
