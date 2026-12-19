# BatiPass

*Le passeport administratif des sous-traitants BTP*

BatiPass s’adresse aux petites entreprises du bâtiment qui facturent des travaux en sous-traitance. Une attestation expirée ou une situation de travaux incohérente peut retarder un paiement. L’application aide le sous-traitant à repérer les blocages et points à vérifier, à corriger son dossier et à préparer une synthèse privée pour le client.

## Premier lancement depuis un clone

Prévoir Git, le SDK .NET 10.0.4xx à partir de 10.0.401, le CLI Aspire et un moteur Docker démarré en mode conteneurs Linux. Utiliser un terminal PowerShell 7.2 ou ultérieur pour les exemples Windows. Libérer les ports 7240, 7379 et 8090 avant de lancer Aspire. Ne pas démarrer Compose en parallèle.

```powershell
git clone https://github.com/KFLandry/BatiPass.git
cd BatiPass
dotnet --version
aspire --version
docker info
dotnet dev-certs https --trust
dotnet tool restore
dotnet restore BatiPass.sln
aspire start --non-interactive --apphost src/AppHost/BatiPass.AppHost.csproj
```

1. Depuis le tableau de bord Aspire, vérifier que PostgreSQL, Keycloak, l’API et le Web sont sains. Les migrations sont appliquées automatiquement.
2. Sur un volume neuf, suivre la [configuration des identités](#identités-de-démonstration-keycloak). Utiliser les paramètres administrateur de cette instance. Définir les mots de passe dans Keycloak, puis configurer le secret client et l’émetteur pour le Web. Les utilitaires de copie Windows supposent un profil local déjà initialisé.
3. Redémarrer le Web avec `aspire resource web restart --apphost src/AppHost/BatiPass.AppHost.csproj`. Ouvrir [BatiPass](https://localhost:7240/). Tester le simulateur sans compte, puis se connecter avec Camille et Inès dans deux profils de navigateur distincts.
4. Pour arrêter les services en conservant les volumes, exécuter `aspire stop --apphost src/AppHost/BatiPass.AppHost.csproj`.

## État du projet

Le [journal de reprise](ETAT.md) indique l’étape en cours, les services locaux et les contrôles effectués. La [feuille de route](docs/iterations.md) liste les critères de chaque itération.

- Le simulateur fonctionne sans compte. Depuis l’accueil, ouvrir **Essayer un exemple**, remplacer 500 € par 600 € et relancer le contrôle. Basculer sur le marché public pour tester Chorus Pro.
- **Mon entreprise** sur `/coffre-fort` appelle `GET /api/entreprise/moi` depuis le serveur Web. L’API vérifie la signature, l’émetteur Keycloak, la durée de validité, l’audience `batipass-api` et le rôle `SousTraitant`. Elle recherche la fiche PostgreSQL associée au `sub` du jeton.
- Pour créer ou modifier une fiche, saisir la raison sociale et le SIRET. Utiliser par exemple **K.M. ÉLECTRICITÉ SARL** et **914 820 352 00013** avec Nabil, comme dans les [données de démonstration](docs/00_donnees_seeder_demo.json). Les espaces sont acceptés. L’API vérifie la clé de Luhn et l’unicité, puis enregistre la fiche dans PostgreSQL. Une erreur conserve les valeurs saisies.

- **Mes justificatifs** sur `/coffre-fort/documents` liste les pièces privées, permet de déposer un PDF et conserve les versions renouvelées. Le contrôleur consulte la file `/admin/validation` et examine les pièces. Un motif est obligatoire en cas de refus. Les échéances sont calculées indépendamment de la décision.
- **Mes chantiers** sur `/chantiers` permet de créer, modifier et consulter des marchés privés ou publics. Depuis la fiche du chantier, saisir une situation, consulter les anomalies et relancer le diagnostic après correction. Les données restent limitées à l’entreprise du compte connecté.
- **Synthèse préparatoire** sur `/chantiers/{id}/synthese` rassemble l’identité, les informations du chantier et l’état des justificatifs. Elle peut être imprimée, mais ne constitue pas le formulaire DC4 officiel.

### Connexion et documents de démonstration

Camille et Nabil arrivent sur la fiche entreprise, Inès sur la file de validation. En développement, les sessions Web restent en mémoire serveur pour réduire la taille des cookies sur localhost. Après redémarrage du Web, relancer la connexion. Si Keycloak affiche HTTP 431, ouvrir [une nouvelle connexion](https://localhost:7240/connexion) dans une fenêtre privée pour comparer avec le profil habituel.

En développement, une fiche initiale de Camille sans pièce reçoit les quatre PDF initiaux du [scénario](docs/00_donnees_seeder_demo.json) si les fichiers sont présents. Les copies restent dans le stockage privé. Les PDF portent le nom et le SIRET de K.M. ÉLECTRICITÉ, distincts de la fiche fictive de Camille. Le PDF 02 est réservé au renouvellement manuel.

## Démarrage local

Installer le SDK .NET 10.0.401 ou un correctif 10.0.4xx ultérieur. Vérifier `dotnet --version` depuis la racine. Si nécessaire sous Windows, utiliser `$env:PATH="$env:USERPROFILE\.dotnet;$env:PATH"` dans chaque terminal.

```powershell
dotnet dev-certs https --trust
dotnet restore BatiPass.sln
```

Choisir **un seul** mode de lancement pour Keycloak. Les trois modes utilisent le port 8090 avec des stockages distincts.

### Lancement complet sur ce poste Windows

Consulter la [fiche des comptes de test](COMPTES-TEST.md). Pour afficher les trois mots de passe sous le profil Windows configuré, double-cliquer sur [Comptes-Test.cmd](Comptes-Test.cmd) ou choisir **4** dans [Connexion-Demo.cmd](Connexion-Demo.cmd).

Double-cliquer sur [Demarrer-BatiPass.cmd](Demarrer-BatiPass.cmd) pour ouvrir [BatiPass](https://localhost:7240/). Le lanceur utilise PowerShell 7.2+, le SDK .NET 10, Aspire et Docker. Il lance Rancher Desktop sur WSL 2 si nécessaire, démarre l’AppHost, attend PostgreSQL, Keycloak, l’API et le Web et contrôle les adresses HTTPS. Sur ce poste, les volumes et les comptes de démonstration sont déjà initialisés. Sur un nouveau poste, suivre aussi la configuration des identités ci-dessous.

Le lanceur s’appuie sur [AppHost.cs](src/AppHost/AppHost.cs). Compose est un mode de lancement distinct qui utilise ses propres volumes. Laisser Rancher Desktop ouvert pendant l’utilisation. Pour arrêter BatiPass en conservant ses données, double-cliquer sur [Arreter-BatiPass.cmd](Arreter-BatiPass.cmd).

Depuis PowerShell à la racine du dépôt, ces commandes correspondent au démarrage, à la vérification avec démarrage si nécessaire et à l’arrêt.

```powershell
.\Demarrer-BatiPass.cmd
.\Demarrer-BatiPass.cmd -NoBrowser
.\Arreter-BatiPass.cmd
```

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

**Accès rapide sous Windows** — Depuis l’Explorateur, double-cliquer sur [Connexion-Demo.cmd](Connexion-Demo.cmd) à la racine du dépôt, puis appuyer sur **1**. Le lanceur copie le mot de passe local. Appuyer sur **O** dans les dix secondes pour le consulter dans une fenêtre locale, puis fermer cette fenêtre avec **OK**. **N** passe directement à la connexion. Le lanceur ouvre [la connexion BatiPass](https://localhost:7240/connexion). Taper `camille` au clavier pour conserver le mot de passe dans le presse-papiers. Utiliser Ctrl+V dans le champ du mot de passe, puis vider le presse-papiers après usage. La console d’administration Keycloak utilise un autre compte. Ce raccourci nécessite un Web actif et des comptes Keycloak initialisés avec les valeurs du fichier Windows local. La copie fonctionne avec Windows PowerShell 5.1 et PowerShell 7.

1. Attendre que [la découverte Keycloak](http://localhost:8090/realms/batipass/.well-known/openid-configuration) réponde. Ouvrir [BatiPass](https://localhost:7240/) et choisir **Se connecter**.
2. Dans un autre terminal, exécuter `./scripts/Start-Keycloak.ps1 -CopyPassword camille`. Saisir `camille` et coller le mot de passe. Vider le presse-papiers après usage. Remplacer le nom par `nabil` ou `ines` pour essayer les autres profils. L’option `admin` concerne uniquement [la console Keycloak](http://localhost:8090/admin/).
3. Dans le menu du compte, choisir **Se déconnecter**. Ouvrir de nouveau [la fiche](https://localhost:7240/coffre-fort) pour vérifier que Keycloak demande une connexion. Le profil `ines` obtient un refus 403 sur cet espace.
4. Arrêter chaque processus par Ctrl+C. Les mots de passe et le realm sont conservés. Une modification manuelle des mots de passe dans la console ne met pas à jour le fichier local.

Le simulateur peut fonctionner sans Keycloak avec les deux derniers terminaux seuls. Pour changer le serveur de l’API hors Aspire, définir `ApiBaseUrl` côté Web. Le profil HTTP seul du Web convient uniquement aux pages publiques.

Le lancement manuel ne configure pas PostgreSQL : les migrations et la fiche de démonstration sont alors ignorées, mais le simulateur public reste disponible. La base et sa persistance sont fournies par Aspire.

### Aspire avec Docker — solution complète

[AppHost.cs](src/AppHost/AppHost.cs) déclare les conteneurs PostgreSQL et Keycloak, leurs volumes, le répertoire d’import du realm et les dépendances des processus Web et API. L’API applique ses migrations EF Core au démarrage et le volume PostgreSQL conserve les données entre les redémarrages. Un moteur compatible Docker avec des conteneurs Linux est nécessaire. Démarrer avec `aspire start --non-interactive --apphost src/AppHost/BatiPass.AppHost.csproj`. Dans le dashboard, repérer les ressources `postgres`, `keycloak`, puis `web`.

Sous Aspire, vérifier l’émetteur publié par Keycloak et configurer le client Web selon la [procédure de première connexion](#identités-de-démonstration-keycloak). Si Keycloak écoute en HTTPS sur le port 8090, enregistrer `https://localhost:8090/realms/batipass` dans `Authentication:Authority` des secrets utilisateur de `src/Web`. Après configuration, exécuter `aspire resource web restart --apphost src/AppHost/BatiPass.AppHost.csproj`. Pour utiliser [Connexion-Demo.cmd](Connexion-Demo.cmd) avec un nouveau volume, initialiser les profils de démonstration avec les mots de passe copiés par le script Windows. Les volumes existants conservent leurs propres identifiants.

L’API prépare le répertoire des documents dans le répertoire de données utilisateur (`%LOCALAPPDATA%\BatiPass\documents` sous Windows). `DocumentStorage:RootPath` permet de choisir un emplacement persistant différent, par exemple un volume privé en déploiement. L’API ne publie pas ce chemin en contenu statique; en déploiement, le garder hors de tout répertoire servi par un hôte Web. Les PDF déposés sont limités à 10 Mo et leur signature `%PDF-` est contrôlée.

### Docker Compose — PostgreSQL et Keycloak

[compose.yaml](compose.yaml) déclare les images `postgres:18.3` et `quay.io/keycloak/keycloak:26.6`. Aspire utilise ses propres déclarations dans [AppHost.cs](src/AppHost/AppHost.cs). Choisir un seul mode à la fois, car tous deux utilisent le port 8090. Compose a ses propres volumes. Un premier démarrage crée une base distincte et nécessite de configurer les comptes Keycloak.

Sur le poste Windows déjà configuré avec Aspire, [Acces-Docker.cmd](Acces-Docker.cmd) affiche les accès `postgres` et `admin`. Pour initialiser Compose avec ces valeurs, utiliser `.\scripts\Acces-Docker.ps1 -PourCompose` dans PowerShell puis passer directement à `docker compose up -d`. Les [instructions de reprise](COMPTES-TEST.md) précisent les ports et les volumes de chaque mode.

Pour choisir des mots de passe propres à Compose, exécuter le bloc suivant depuis PowerShell 7 à la racine du dépôt. Au redémarrage, utiliser les valeurs définies à la création des volumes.

```powershell
$env:KC_BOOTSTRAP_ADMIN_PASSWORD = Read-Host "Administration Keycloak" -MaskInput
$env:POSTGRES_PASSWORD = Read-Host "PostgreSQL" -MaskInput
docker compose up -d
docker compose ps
```

Dans ce même terminal, une fois PostgreSQL prêt, démarrer l’API avec sa chaîne de connexion. La migration EF Core crée les tables et la fiche de démonstration.

```powershell
$db = [System.Data.Common.DbConnectionStringBuilder]::new()
$db.ConnectionString = "Host=127.0.0.1;Port=5432;Database=batipass;Username=postgres"
$db["Password"] = $env:POSTGRES_PASSWORD
$env:ConnectionStrings__batipass = $db.ConnectionString
dotnet run --project src/ApiService --launch-profile http
```

Pour le Web, suivre la section suivante avec le compte d’administration `admin`. Dans le terminal Web, définir `$env:Authentication__Authority = "http://localhost:8090/realms/batipass"` ainsi que le secret du client Compose, puis lancer `dotnet run --project src/Web --launch-profile https`. Utiliser `docker compose stop` pour arrêter les deux conteneurs en conservant les volumes. Pour lancer uniquement Keycloak, utiliser `docker compose up -d keycloak`.

### Identités de démonstration Keycloak

Le [realm de développement](src/AppHost/Keycloak/batipass-realm.json) prépare trois identités. Seul le script autonome de lancement de Keycloak Java configure automatiquement les mots de passe. Avec Aspire ou Compose, effectuer les étapes suivantes sur une installation neuve.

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
| AppHost | Orchestration locale de PostgreSQL, Keycloak, ApiService et Web. |
| ServiceDefaults | Découverte de services, résilience HTTP, OpenTelemetry et sondes de santé. |
| ApiService | API ASP.NET Core, validation FluentValidation, accès PostgreSQL avec EF Core et diagnostics enregistrés par chantier. La simulation publique reste en mémoire. |
| Web | Blazor avec simulateur interactif côté serveur, client HTTP typé, CSS responsive, illustrations SVG et police Manrope hébergée localement. |
| Shared | Rôles, types de marché et contrats de l’API, dont les diagnostics historisés et la synthèse préparatoire. |
| BatiPass.Tests | Tests xUnit du realm, du simulateur et des accès Web avec serveur de test. |

## Parcours du MVP

| Accès | Pages et actions prévues |
| --- | --- |
| Visiteur | Accueil `/`, référentiel public et simulateur `/simulateur` avec audit en mémoire. |
| SousTraitant | Fiche de sa propre entreprise et coffre `/coffre-fort` pour déposer ou renouveler une pièce. Suivi temporel (valide, échéance à moins de 30 jours, expirée) indépendant de la décision du contrôleur (en attente, validée, refusée). |
| SousTraitant | Création, liste, modification et consultation de ses chantiers sur `/chantiers` et `/chantiers/{id}`. |
| SousTraitant | Synthèse préparatoire imprimable sur `/chantiers/{id}/synthese`; ce document privé n’est pas le formulaire DC4 officiel. |
| AdminConformite | File des justificatifs en attente sur `/admin/validation`, consultation des PDF et validation ou refus motivé. |

Le contrôle repose sur des données saisies et des règles déterministes. L’OCR et l’envoi à une plateforme de facturation sont hors périmètre.

## Données prévues

| Table | Données et relations |
| --- | --- |
| Entreprises | Raison sociale, SIRET unique et propriétaire identifié par le `sub` Keycloak. Une entreprise possède plusieurs pièces et chantiers. La migration initiale crée une fiche fictive pour Camille; Nabil n’a pas de fiche précréée. |
| DocumentsVigilance | Type (URSSAF, Kbis, décennale, CIBTP), référence, fichier, dates, décision et motif de refus. Chaque pièce appartient à une entreprise. |
| Chantiers | Client et SIRET, marché privé ou public, montant HT, paramètres Chorus, clauses et dates contractuelles, retenue ou caution. Chaque chantier appartient à une entreprise. |
| FacturesSituations | Numéro, date, avancement cumulé, montants, TVA, mention d’autoliquidation, verdict et contexte contractuel historisé. Chaque situation concerne un chantier. |
| AnomaliesAudit | Règle, sévérité, explication et action corrective. Chaque anomalie concerne une situation auditée. |

EF Core gère le schéma par migrations. Les diagnostics et synthèses privées sont disponibles; l’envoi à une plateforme de facturation et l’OCR restent hors périmètre.

## Contrat REST

Les routes publiques et les routes authentifiées livrées sont listées ci-dessous. Les routes prévues aux itérations ultérieures sont indiquées comme telles.

| Accès | Méthodes et routes | Fonction |
| --- | --- | --- |
| Public | `GET /api/public/regles`, `POST /api/public/simuler-facture` | Consulter les règles et simuler une facture sans sauvegarde. |
| SousTraitant | `GET`, `PUT /api/entreprise/moi` | Lire et modifier sa fiche entreprise. |
| SousTraitant | `GET`, `POST /api/documents` | Lister et déposer ses pièces; les fichiers sont accessibles uniquement au propriétaire. |
| SousTraitant | `GET`, `POST /api/chantiers`; `GET`, `PUT /api/chantiers/{id}` | Lister, créer, consulter et modifier ses chantiers. |
| SousTraitant | `POST /api/chantiers/{id}/factures/auditer` | Enregistre une tentative avec blocages ou points à vérifier. Saisie invalide (400) sans écriture. |
| SousTraitant | `GET /api/chantiers/{id}/factures` | Historique du chantier, diagnostic le plus récent en premier. |
| SousTraitant | `GET /api/chantiers/{id}/synthese` | Synthèse privée de l’entreprise, du chantier et des états de pièces. |
| AdminConformite | `GET /api/admin/dossiers`, `GET /api/admin/documents/{id}/fichier`, `PATCH /api/admin/documents/{id}/decision` | Consulter la file et le PDF, puis rendre une décision. |

L’API vérifie l’émetteur, l’audience et les rôles du JWT. Chaque opération du sous-traitant est limitée à l’entreprise associée à son `sub`.

## Rejouer le diagnostic d’une situation

Sur un nouveau chantier privé de 60 000 € HT avec retenue de 5 %, renseigner les clauses et dates connues. Pour tester l’autoliquidation, l’activer au contrat. Utiliser les pièces de démonstration après validation du PDF 02. Saisir la date du 14/12/2026, 12 000 € HT, une TVA à 0 % et cocher la mention d’autoliquidation.

1. Soumettre 20 % avec une retenue de 600 €. L’avancement passe à 20 %. Des points « À vérifier » peuvent rester visibles.
2. Soumettre 40 % avec les mêmes données et 500 € de retenue. Le rapport indique la correction attendue.
3. Remplacer 500 € par 600 € et relancer à 40 %. Les trois rapports restent visibles après rechargement.

Seule la dernière situation progressive sans blocage fixe le seuil d’avancement. Les attestations sont évaluées à la date du contrôle URSSAF ou de l’ouverture des travaux selon le contrat. Le contrôle porte sur les métadonnées déclarées. Le numéro de facture est facultatif. Pour un marché public, renseigner les références Chorus dans **Modifier le chantier**.

## Règles d’audit

Les anomalies sont classées en **Bloquante**, **Attention** ou **À vérifier**. Un rappel « Attention » signale une échéance URSSAF dans les 30 jours suivant la date de facture si aucune pièce validée ne la couvre. Un point inconnu ou une pièce à confirmer ne bloque pas, à lui seul, l’avancement. Les règles utilisent les clauses et dates déclarées, sans vérifier les documents auprès d’une source officielle.

| Contrôle | Résultat attendu |
| --- | --- |
| Vigilance URSSAF | Pour un contrat d’au moins 5 000 € HT, signaler si le justificatif validé ne couvre pas l’échéance calculée à la signature puis par périodes de six mois jusqu’au terme. |
| Assurance décennale | Contrôler la pièce à la date d’ouverture seulement si le contrat exige cette assurance. Clause ou date inconnue : « À vérifier ». |
| Autoliquidation | Appliquer le taux de TVA à 0 % et la mention uniquement si la clause du contrat l’indique; une clause inconnue est « À vérifier ». |
| Chorus Pro | Signaler les références manquantes comme « À vérifier ». Leur présence n’est pas une confirmation de leur validité auprès du destinataire. |
| Avancement | Seule une progression supérieure à la précédente et inférieure ou égale à 100 % fait avancer le chantier. Les reprises et corrections non progressives sont signalées sans être assimilées à une facture irrégulière. |
| Retenue de garantie | Comparer au taux contractuel (0 à 5 %) appliqué au HT facturé. Si la retenue est remplacée par une caution, ne pas calculer de retenue et demander une vérification manuelle de la caution. |
| Identité et justificatifs | Vérifier localement le format du SIRET; l’existence du client et l’authenticité des pièces restent à confirmer auprès de sources compétentes. |

La synthèse imprimable est un document de préparation privé, pas le formulaire DC4 officiel. Son contenu et les justificatifs doivent être vérifiés avant transmission.

## Vérifications et intégration continue

```sh
dotnet tool restore
dotnet csharpier check .
dotnet build BatiPass.sln -c Release --no-restore
dotnet test BatiPass.sln -c Release --no-build
```

Le [workflow GitHub Actions](.github/workflows/ci.yml) lance la restauration, la compilation Release, le contrôle CSharpier et les tests à chaque push ou pull request vers `main`. Les tests couvrent les rôles du realm, la validation des valeurs, les contrôles privé et public, la correction de la retenue et son arrondi au centime.
