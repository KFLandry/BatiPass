# BatiPass — reprise de session

**14 décembre 2026 · I2.3 terminée — Connexion et déconnexion.** Le Web utilise maintenant Keycloak. La fiche entreprise reste temporaire. Prochaine étape sur feu vert de l’utilisateur, **I2.4 — PostgreSQL**.

## Redémarrer sur ce poste Windows

À la dernière vérification, trois processus tournaient hors Docker. Leur disponibilité peut changer après la fermeture d’une session. Depuis la racine, dans PowerShell 7, identifier les ports encore ouverts.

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
- Camille et Nabil ont le rôle `SousTraitant`. Inès a uniquement `AdminConformite`. Le refus 403 sur la fiche pour Inès est attendu. Son écran viendra en I4. L’aperçu public `/apercu/entreprise` a été retiré.
- Le serveur local est une installation Java persistante liée à la boucle locale. Il n’apparaît donc pas dans Docker. [AppHost.cs](src/AppHost/AppHost.cs) décrit l’orchestration Aspire. [compose.yaml](compose.yaml) fournit une autre option pour Keycloak seul. Ne lancer qu’un mode à la fois sur 8090. Les données et secrets sont distincts. Voir le [README](README.md) pour basculer.

**Accès rapide sous Windows** — Depuis l’Explorateur, double-cliquer sur [Connexion-Demo.cmd](Connexion-Demo.cmd) à la racine du dépôt, puis appuyer sur **1**. Le lanceur copie le mot de passe local et ouvre [la connexion BatiPass](https://localhost:7240/connexion). Taper `camille` au clavier pour conserver le mot de passe dans le presse-papiers. Utiliser Ctrl+V dans le champ du mot de passe, puis vider le presse-papiers après usage. La console d’administration Keycloak utilise un autre compte. Ce raccourci suppose que le Web et Keycloak fonctionnent déjà en mode Windows local.

### Incident de connexion sur le poste Windows

Les essais sur la console d’administration du realm master et les échecs de connexion sur batipass sont distincts. Les deux comptes de démonstration `camille` et `nabil` ont réussi la connexion puis la déconnexion via le Web avec les valeurs fournies par le script (copie interceptée en mémoire). Aucun mot de passe modifié. Le menu du lanceur a été testé en simulant la copie et l’ouverture du navigateur. La cause exacte côté utilisateur reste à confirmer. I2.4 en attente.

## État du code

- I1 — Accueil, simulateur, référentiel public, audit en mémoire et workflow GitHub Actions. L’interface en français reste épurée, mobile et ordinateur, avec Blazor, Manrope, orange et bleu nuit.
- I2.1 et I2.2 — Espace entreprise, formulaire temporaire et [import du realm](src/AppHost/Keycloak/batipass-realm.json). Les identifiants Keycloak stables serviront à associer la fiche au `sub`.
- I2.3 — [Session Web](src/Web/Authentification.cs), cookie HTTPS, OIDC avec PKCE, contrôle de rôle, déconnexion POST avec protection antifalsification et retour vers l’accueil. Les secrets locaux ne sont pas versionnés.
- Les changements des itérations sont dans l’arbre de travail, sans commit ni push de l’assistant. Vérifier `git status -sb`, y compris les fichiers non suivis.

## Vérifications et limites

- Compilation Release sans erreur ni avertissement, 20 tests réussis et contrôle CSharpier réussi. Commandes dans le [README](README.md#vérifications-et-intégration-continue).
- Après redémarrage de Keycloak et du Web, la découverte répond, le Web renvoie 200 et la sonde API indique Healthy. Les trois profils ont été revérifiés après redémarrage.

- Connexions réelles via le Web pour les trois comptes, vérification des droits, déconnexion locale et Keycloak, nouvelle demande d’identifiants. Le parcours de Camille a également été essayé dans Chrome.
- Docker était arrêté. Configuration Compose vérifiée avec `docker-compose config --quiet` et variable d’administration temporaire. Le démarrage des conteneurs et la CI distante restent à vérifier.
- I2.4 remplace SQL Server par PostgreSQL dans Aspire et introduit EF Core. Puis I2.5 apporte la validation JWT et la lecture de la fiche par l’API, I2.6 la sauvegarde et I2.7 la recette. Pour l’instant, seules les routes publiques métier existent dans l’API. Ne pas confondre l’aperçu en mémoire avec une fiche persistée.

## Repères pour la suite

[Feuille de route](docs/iterations.md) · [Consignes locales](../dotnet-course/consignes-projet.md) · [TP](../dotnet-course/tp-aspire/README.md) · [Analyse produit](https://docs.google.com/document/d/15yNAdV_soHazSZ08-9krREqeJP3--ZRdoXBggqOvFWQ/edit?usp=sharing).

Présenter des étapes courtes et démontrables. L’utilisateur veut essayer chaque étape avant de poursuivre. Présentation le 14 décembre 2026 et remise le 21 décembre. Mettre à jour ce fichier à chaque étape, sans y exposer de secrets.
