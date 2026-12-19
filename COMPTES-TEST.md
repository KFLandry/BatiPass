# BatiPass · Accès locaux

**Pour voir les mots de passe de PostgreSQL et de Keycloak**, double-cliquer sur [Acces-Docker.cmd](Acces-Docker.cmd) à la racine du dépôt. Les deux valeurs sont lues dans les secrets utilisateur .NET de l’AppHost, même si les conteneurs sont arrêtés.

| Service | Identifiant | Accès avec Aspire | Variable Docker Compose |
| --- | --- | --- | --- |
| PostgreSQL | `postgres` | Base `batipass` sur `localhost`. Lire le port actuel sur la ligne `postgres` de `aspire describe` | `POSTGRES_PASSWORD` |
| Keycloak | `admin` | [Console d’administration](https://localhost:8090/admin/) du domaine `master`. Sélectionner ensuite `batipass` | `KC_BOOTSTRAP_ADMIN_PASSWORD` |

### Démarrer l’application complète avec les données actuelles

Double-cliquer sur [Demarrer-BatiPass.cmd](Demarrer-BatiPass.cmd). Aspire démarre les deux conteneurs Docker, l’API et le Web avec les volumes existants. Les accès techniques sont chargés automatiquement.

### Démarrer uniquement PostgreSQL et Keycloak via Compose

Compose a ses propres volumes. Le premier lancement crée une base et un domaine indépendants. Les identifiants ci-dessus servent à les initialiser. Si des volumes Compose existent déjà, ils conservent leurs mots de passe d’origine.

Pour basculer depuis Aspire, fermer BatiPass avec [Arreter-BatiPass.cmd](Arreter-BatiPass.cmd) et laisser Rancher Desktop ouvert. Dans PowerShell à la racine du dépôt, exécuter les commandes suivantes.

```powershell
.\scripts\Acces-Docker.ps1 -PourCompose
docker compose up -d
docker compose ps
```

Le script charge les deux variables dans le terminal courant. PostgreSQL est accessible sur `127.0.0.1:5432` et la [console Keycloak Compose](http://localhost:8090/admin/) utilise HTTP. Pour revenir à Aspire, lancer `docker compose stop` dans le même terminal, fermer celui-ci et double-cliquer sur `Demarrer-BatiPass.cmd`. Pour poursuivre en mode Compose, voir [le guide de configuration](README.md#docker-compose--postgresql-et-keycloak).

## Comptes de test de l’application

**Pour voir les trois mots de passe**, double-cliquer sur [Comptes-Test.cmd](Comptes-Test.cmd) dans l’Explorateur Windows. La fenêtre fonctionne aussi quand BatiPass est arrêté. Les valeurs sont lues directement dans le profil Windows de ce poste.

| Choix dans Connexion-Demo.cmd | Identifiant à taper | Profil | Scénario |
| --- | --- | --- | --- |
| 1 | `camille` | Camille Morel, sous-traitante | Consulter la fiche existante et les justificatifs de démonstration. |
| 2 | `nabil` | Nabil Benali, sous-traitant | Créer une fiche à la première visite, puis la retrouver après reconnexion. |
| 3 | `ines` | Inès Laurent, contrôleuse | Ouvrir la file de validation. Le refus 403 sur les pages sous-traitant est attendu. |
| 4 | Les trois comptes | Consultation locale | Afficher les mots de passe et choisir celui à copier. |

## Relancer BatiPass seul

1. Dans le dossier BatiPass, double-cliquer sur [Demarrer-BatiPass.cmd](Demarrer-BatiPass.cmd). Laisser Rancher Desktop ouvert. Sur ce poste, Aspire retrouve les paramètres PostgreSQL et Keycloak. Le démarrage ne demande aucun mot de passe.
2. Attendre l’ouverture de [l’accueil](https://localhost:7240/). Cliquer sur **Se connecter** ou ouvrir [la connexion BatiPass](https://localhost:7240/connexion).
3. Taper l’identifiant au clavier. Dans la fenêtre **Comptes de test**, cliquer sur **Copier** sur la même ligne, puis faire **Ctrl+V** dans le champ **Mot de passe**. Si la copie échoue, cliquer sur le texte visible pour le sélectionner, puis faire **Ctrl+C**. La saisie manuelle reste possible.
4. Pour changer de compte, ouvrir le menu du profil et choisir **Se déconnecter**. Pour arrêter la pile en conservant les données, double-cliquer sur [Arreter-BatiPass.cmd](Arreter-BatiPass.cmd).

[Connexion-Demo.cmd](Connexion-Demo.cmd) permet aussi de choisir directement un profil et d’ouvrir la connexion. Le choix **4** affiche la même fenêtre que [Comptes-Test.cmd](Comptes-Test.cmd).

## Si la connexion échoue

- Si le site est inaccessible, relancer le lanceur de démarrage. Il contrôle les quatre services. Utiliser uniquement le mode Aspire pour retrouver les volumes configurés sur ce poste.
- Si Keycloak demande un compte administrateur, revenir à [la connexion de l’application](https://localhost:7240/connexion). Les trois comptes appartiennent au domaine `batipass`. Le compte technique `admin` sert à la console Keycloak.
- Si la liste est vide ou inaccessible, vérifier le profil Windows qui a créé `%LOCALAPPDATA%\BatiPass\comptes.xml`. Windows protège les mots de passe pour ce profil. Une modification dans la console Keycloak ou un nouveau volume peut rendre les valeurs locales obsolètes.
- Fermer la fenêtre des comptes et vider le presse-papiers après usage.
