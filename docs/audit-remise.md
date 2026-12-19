# BatiPass — audit de remise du 19 décembre 2026

**Décision proposée — publier la version locale après revue des fichiers.** Le code local couvre les critères techniques observables du sujet du trimestre (`../dotnet-course/consignes-projet.md`). Le dépôt public actuel ne permet pas de les démontrer tous. Échéance indiquée par le sujet, 21 décembre 2026. Ce rapport décrit la situation avant la préparation de la livraison. Consulter [le journal de reprise](../ETAT.md) pour les vérifications ultérieures.

## Ce que récupère le correcteur

L’API GitHub consultée sans authentification indique que [BatiPass](https://github.com/KFLandry/BatiPass) est public. La branche main pointe sur [5dadb91](https://github.com/KFLandry/BatiPass/tree/5dadb9144a46933932915b1633f96803723e14fe), également le dernier commit local. La [CI du 14 décembre](https://github.com/KFLandry/BatiPass/actions/runs/49263774025) est réussie sur cette version. Le programme API de ce commit expose le simulateur public, sans les routes métier privées. Son AppHost ne déclare pas PostgreSQL. Il manque le DbContext, les migrations et les écrans métier récents.

Avant ce rapport, 23 fichiers suivis étaient modifiés et 68 nouveaux fichiers restaient hors index. Rien n’était préparé dans l’index. Un commit limité aux fichiers déjà suivis omettrait notamment les six migrations, leurs entités, les clients API, les nouvelles pages et des tests.

## Contrôle de la version de travail

| Exigence du sujet | Constat et preuve locale |
| --- | --- |
| Application répondant à un besoin | Le sous-traitant suit ses justificatifs, prépare une situation, corrige les écarts et retrouve ses diagnostics. Le contrôleur valide ou refuse les pièces. |
| Blazor et ASP.NET Core | [Composants Razor](../src/Web/Components) et [API](../src/ApiService/Program.cs) dans des projets séparés. |
| Au moins quatre pages, publiques, authentifiées et réservées par rôle | Neuf écrans métier. Accueil, règles et simulateur publics. Entreprise, justificatifs, liste, détail et synthèse des chantiers réservés aux sous-traitants. Validation réservée aux administrateurs de conformité. La page de refus exige aussi une session sans condition de rôle. |
| Deux rôles et OAuth 2.0 ou OIDC | [Keycloak](../src/AppHost/Keycloak/batipass-realm.json), [connexion OIDC](../src/Web/Authentification.cs), validation des jetons [côté API](../src/ApiService/EntrepriseEndpoints.cs). Rôles SousTraitant et AdminConformite. |
| Quatre tables liées et EF Core | [Cinq tables métier](../src/ApiService/Data/BatiPassDbContext.cs). Entreprises reliées aux documents et aux chantiers, chantiers aux situations, situations aux anomalies. Le sujet autorise PostgreSQL. |
| REST public et protégé | GET /api/public/regles, POST /api/public/simuler-facture, [routes des chantiers](../src/ApiService/ChantiersEndpoints.cs) et [administration](../src/ApiService/AdministrationEndpoints.cs). Contrôle des rôles et filtrage par propriétaire. |
| Aspire | [AppHost](../src/AppHost/AppHost.cs) déclare PostgreSQL, Keycloak, Web et API avec références et attentes de démarrage. Compose est une alternative locale. |
| Qualité | Projets séparés, contrats partagés, injection de dépendances, tests de validation et d’isolation. Amélioration possible après la remise, extraire les règles du gestionnaire AuditerAsync pour les tester séparément. |
| CI et dépôt public | [Workflow](../.github/workflows/ci.yml) présent et actif sur main et les demandes de fusion vers main. Exécution distante de la version finale à confirmer. |
| README racine | [Prérequis et lancement](../README.md#démarrage-local), configuration des comptes et solutions de secours présents. Sur un nouveau poste, prévoir le premier paramétrage de Keycloak. La fiche de comptes locale dépend du profil Windows. |
| Confidentialité | Recherche ciblée de noms de fichiers sensibles et de motifs usuels de secrets dans les textes locaux et les deux commits. Aucun résultat suspect détecté. Ce contrôle ne couvre pas le contenu des PDF, les métadonnées ni tous les formats de secrets. |

## Vérifications réellement effectuées

- Commandes du workflow rejouées sous Windows. Restauration des outils et de la solution, compilation Release sans avertissement ni erreur, CSharpier sur 53 fichiers, 64 tests réussis sans omission. EF ne détecte aucun changement depuis la dernière migration.
- Comparaison de la branche distante et du contenu de HEAD avec les sources locales. Vérification du workflow, de la visibilité et du dernier résultat via l’API GitHub.
- Les essais antérieurs de Chrome et PostgreSQL figurent dans [ETAT.md](../ETAT.md). Aucun lancement sur poste vierge ni nouvelle recette navigateur pendant cet audit. Les tests EF en mémoire ne remplacent pas PostgreSQL. L’exécution locale ne certifie pas le futur résultat Ubuntu.

## Ordre de remise recommandé

1. **Avant publication**, relire les fichiers à inclure, notamment les PDF de démonstration, les références personnelles dans les notes et les scripts de configuration. Garder hors dépôt les identifiants locaux, jetons et données privées. Vérifier la liste préparée avec `git diff --cached --name-status` et `git diff --cached --check`.
2. **Documentation**, harmoniser le scénario README avec la fiche. À 20 % avec 600 € de retenue, l’avancement est accepté même si « À vérifier » apparaît. Pour une nouvelle situation, les dates de contrôle dépendent du contrat. L’URSSAF suit la signature et les échéances semestrielles. L’assurance demandée est contrôlée à l’ouverture. Faire apparaître clairement le prérequis CLI Aspire pour la commande de démarrage.
3. **Après autorisation de publication**, créer le commit complet, publier sur GitHub puis vérifier le SHA et la CI de cette révision. Depuis un clone neuf, reprendre le README, essayer le simulateur, les deux rôles et la persistance des données après redémarrage. Vérifier la soumission après une session prolongée, une redirection intermittente ayant déjà été observée.
4. **Présentation**, le sujet principal indique 5 minutes de pitch orienté client et 5 minutes de démonstration le 14 décembre. Le plan de séance 08 propose 8 minutes et 2 minutes d’échanges. Retenir la consigne spécifique du projet sauf indication contraire du professeur. La tenue de la présentation et son minutage ne sont pas vérifiables dans Git.

Le sujet ne demande ni déploiement public de l’application, ni inscription autonome, ni DC4 officiel, ni OCR, ni connexion à Chorus Pro. Ces ajouts ne conditionnent pas la remise. Les bibliothèques suggérées et les tests sont facultatifs selon le sujet.
