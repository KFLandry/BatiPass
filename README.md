# BatiPass

*Le passeport administratif des sous-traitants BTP*

BatiPass s’adresse aux petites entreprises du bâtiment qui facturent des travaux en sous-traitance. Une attestation expirée ou une situation de travaux incohérente peut retarder un paiement. Le MVP aidera le sous-traitant à repérer la cause du blocage, à corriger son dossier et à préparer son envoi au client.

## État du projet

Le [journal de reprise](ETAT.md) indique l’étape en cours, les services locaux et les contrôles effectués. La [feuille de route](docs/iterations.md) liste les critères de chaque itération.

- Le simulateur fonctionne sans compte. Depuis l’accueil, ouvrir **Essayer un exemple**, remplacer 500 € par 600 € et relancer le contrôle. Basculer sur le marché public pour tester Chorus Pro.
- **Mon entreprise** sur `/coffre-fort` utilise la connexion Keycloak et le rôle `SousTraitant`. La fiche reste un aperçu en mémoire. Utiliser uniquement des données fictives. Quitter ou recharger la page efface la saisie.
- La persistance PostgreSQL et les routes API de la fiche viendront en I2.4 à I2.6. Le simulateur ignore encore les pièces, l’avancement et le SIRET.

## Démarrage local

Installer le SDK .NET 10.0.401 ou un correctif 10.0.4xx ultérieur. Vérifier `dotnet --version` depuis la racine. Si nécessaire sous Windows, utiliser `$env:PATH="$env:USERPROFILE\.dotnet;$env:PATH"` dans chaque terminal.

```powershell
dotnet dev-certs https --trust
dotnet restore BatiPass.sln
```

Choisir **un seul** mode de lancement pour Keycloak. Les trois modes utilisent le port 8090 avec des stockages distincts.

### Windows sans Docker

PowerShell 7.2 ou ultérieur et Java 21 ou 25 sont nécessaires. Le script utilise le runtime de Rider s’il est disponible, sinon `JAVA_HOME`. Ouvrir trois terminaux à la racine et lancer les commandes dans cet ordre.

```powershell
# Terminal 1
./scripts/Start-Keycloak.ps1
# Terminal 2
dotnet run --project src/ApiService --launch-profile http
# Terminal 3
dotnet run --project src/Web --launch-profile https
```

Au premier lancement, le [script](scripts/Start-Keycloak.ps1) télécharge et vérifie Keycloak 26.6.4, prépare les mots de passe et fournit le secret du client au projet Web via la clé .NET `Authentication:LocalClientSecret`. Le serveur écoute sur la boucle locale. Les données persistent dans `%LOCALAPPDATA%\BatiPass\keycloak-26.6.4\data`. Les identifiants locaux sont chiffrés par Windows dans `%LOCALAPPDATA%\BatiPass\comptes.xml` pour le compte Windows courant.

**Accès rapide sous Windows** — Depuis l’Explorateur, double-cliquer sur [Connexion-Demo.cmd](Connexion-Demo.cmd) à la racine du dépôt, puis appuyer sur **1**. Le lanceur copie le mot de passe local et ouvre [la connexion BatiPass](https://localhost:7240/connexion). Taper `camille` au clavier pour conserver le mot de passe dans le presse-papiers. Utiliser Ctrl+V dans le champ du mot de passe, puis vider le presse-papiers après usage. La console d’administration Keycloak utilise un autre compte. Ce raccourci suppose que le Web et Keycloak fonctionnent déjà en mode Windows local.

1. Attendre que [la découverte Keycloak](http://localhost:8090/realms/batipass/.well-known/openid-configuration) réponde. Ouvrir [BatiPass](https://localhost:7240/) et choisir **Se connecter**.
2. Dans un autre terminal, exécuter `./scripts/Start-Keycloak.ps1 -CopyPassword camille`. Saisir `camille` et coller le mot de passe. Vider le presse-papiers après usage. Remplacer le nom par `nabil` ou `ines` pour essayer les autres profils. L’option `admin` concerne uniquement [la console Keycloak](http://localhost:8090/admin/).
3. Dans le menu du compte, choisir **Se déconnecter**. Ouvrir de nouveau [la fiche](https://localhost:7240/coffre-fort) pour vérifier que Keycloak demande une connexion. Le profil `ines` obtient un refus 403 sur cet espace.
4. Arrêter chaque processus par Ctrl+C. Les mots de passe et le realm sont conservés. Une modification manuelle des mots de passe dans la console ne met pas à jour le fichier local.

Le simulateur peut fonctionner sans Keycloak avec les deux derniers terminaux seuls. Pour changer le serveur de l’API hors Aspire, définir `ApiBaseUrl` côté Web. Le profil HTTP seul du Web convient uniquement aux pages publiques.

### Aspire avec Docker — solution complète

[AppHost.cs](src/AppHost/AppHost.cs) déclare les conteneurs SQL Server et Keycloak, leurs volumes, le répertoire d’import du realm et les dépendances des processus Web et API. Un moteur compatible Docker avec des conteneurs Linux est nécessaire. Démarrer avec `aspire run --apphost src/AppHost/BatiPass.AppHost.csproj`. Dans le dashboard, repérer la ressource `keycloak`, puis `web`. Aspire gère les mots de passe de développement via les paramètres `Parameters:sql-password` et `Parameters:keycloak-password` du projet AppHost. Conserver les mêmes valeurs pour les volumes réutilisés.

### Docker Compose — Keycloak seul

Le fichier [compose.yaml](compose.yaml) permet de lancer uniquement Keycloak avec son propre volume. Dans PowerShell 7, définir le mot de passe d’administration hors du dépôt, puis utiliser Compose.

```powershell
$env:KC_BOOTSTRAP_ADMIN_PASSWORD = Read-Host "Mot de passe administrateur local" -MaskInput
docker compose up -d keycloak
docker compose logs -f keycloak
```

Selon l’installation, la commande est `docker-compose`. La [console](http://localhost:8090/admin/) utilise le compte `admin`. Lancer ensuite l’API et le Web comme dans les terminaux 2 et 3. Arrêter le conteneur avec `docker compose stop keycloak` pour conserver le volume.

### Identités de démonstration Keycloak

Le [realm de développement](src/AppHost/Keycloak/batipass-realm.json) prépare trois identités. Le script Windows configure automatiquement leurs mots de passe. Sous Aspire ou Compose, effectuer les étapes manuelles ci-dessous.

| Identifiant | Nom | Rôle | Usage prévu |
| --- | --- | --- | --- |
| `camille` | Camille Morel | `SousTraitant` | Consulter une entreprise existante |
| `nabil` | Nabil Benali | `SousTraitant` | Créer une seconde fiche et tester le cloisonnement |
| `ines` | Inès Laurent | `AdminConformite` | Contrôler les justificatifs |

1. Ouvrir la console depuis le dashboard Aspire ou depuis le lien Compose. Sélectionner le realm `batipass`.
2. Dans **Users**, ouvrir chaque profil et vérifier le rôle dans **Role mapping**. Dans **Credentials**, définir un mot de passe local distinct. Pour un compte de démo sans changement au premier accès, désactiver **Temporary** et retirer **Update Password** des actions requises si elle figure encore dans **Details**.
3. Dans **Clients → batipass-web → Credentials**, récupérer le secret du client. Sous PowerShell 7, le fournir dans le terminal qui lancera le Web via `$env:Authentication__ClientSecret = Read-Host "Secret du client Web" -MaskInput` ou dans les secrets utilisateur du projet `src/Web` sous `Authentication:ClientSecret`. Cette clé est prioritaire sur le secret du script Windows. La retirer avant de revenir au mode Windows local. Ne versionner aucun secret.
4. Ouvrir `/realms/batipass/.well-known/openid-configuration` à partir de l’URL Keycloak publiée. Si l’émetteur diffère de `http://localhost:8090/realms/batipass`, définir `Authentication__Authority` côté Web avec sa valeur exacte. Relancer le Web avec ces paramètres. Hors développement, utiliser HTTPS pour le serveur d’identité.

Le client confidentiel `batipass-web` utilise le flux Authorization Code avec PKCE S256. Les seules adresses de retour prévues sont `https://localhost:7240/signin-oidc` et `https://localhost:7240/signout-callback-oidc`. Conserver le profil Web HTTPS pour la connexion. Les rôles applicatifs sont transmis dans le tableau `role` des deux jetons. Le jeton d’accès doit inclure l’audience `batipass-api`. Le jeton d’identité est destiné à `batipass-web`. Chaque compte possède un identifiant `sub` stable lors d’un import neuf.

**Si le realm existe déjà**, un redémarrage conserve sa configuration. Pour reprendre l’ancien realm qui ne contenait que les rôles, utiliser une instance de développement neuve avec un stockage distinct et y importer le JSON complet. Conserver l’ancien volume. Pour mettre à jour sur place, comparer les scopes `basic`, `profile` et `batipass-api` avec le fichier, ajouter les mappers manquants, créer ou mettre à jour le client, lui attribuer les trois scopes par défaut et limiter ses rôles aux deux rôles BatiPass. Ajouter ensuite les comptes absents. Préserver les identifiants des comptes existants et utiliser leurs `sub` réels pour les futures fiches. Voir la [documentation des imports Keycloak](https://www.keycloak.org/server/importExport).

## Architecture

| Projet | Responsabilité |
| --- | --- |
| AppHost | Orchestration locale de SQL Server, Keycloak, ApiService et Web. |
| ServiceDefaults | Découverte de services, résilience HTTP, OpenTelemetry et sondes de santé. |
| ApiService | API ASP.NET Core, validation FluentValidation et contrôles de facture en mémoire. |
| Web | Blazor avec simulateur interactif côté serveur, client HTTP typé, CSS responsive, illustrations SVG et police Manrope hébergée localement. |
| Shared | Rôles, types de marché et contrats de simulation. |
| BatiPass.Tests | Tests xUnit du realm, du simulateur et des accès Web avec serveur de test. |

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

## Contrat REST

Les deux routes publiques sont disponibles. Les routes authentifiées sont prévues pour les itérations suivantes.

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
dotnet tool restore
dotnet csharpier check .
dotnet build BatiPass.sln -c Release --no-restore
dotnet test BatiPass.sln -c Release --no-build
```

Le [workflow GitHub Actions](.github/workflows/ci.yml) lance la restauration, la compilation Release, le contrôle CSharpier et les tests à chaque push ou pull request vers `main`. Les tests couvrent les rôles du realm, la validation des valeurs, les contrôles privé et public, la correction de la retenue et son arrondi au centime.
