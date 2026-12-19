# BatiPass — Itérations fonctionnelles du MVP

Chaque itération livre un parcours utilisable depuis Blazor, avec les routes API, les règles, les données et les tests nécessaires. Les cases indiquent les vérifications à réussir avant de considérer le parcours comme livré.

| Itération | Résultat à montrer | Dépend de |
| --- | --- | --- |
| 1 | Un visiteur corrige une facture simulée | Socle existant |
| 2 | Un sous-traitant retrouve sa fiche entreprise après reconnexion | Socle existant |
| 3 | Il repère une attestation expirée et la renouvelle | 2 |
| 4 | Un contrôleur examine la pièce et le sous-traitant voit sa décision | 3 |
| 5 | Le sous-traitant ouvre un chantier privé ou public | 2 |
| 6 | Il corrige une situation bloquée et retrouve son rapport | 1, 4 et 5 |
| 7 | Il imprime le dossier du chantier | 4 et 5, puis 6 pour la démonstration complète |

L’ordre privilégie une première démonstration publique, puis un parcours complet entre deux rôles. La gestion des chantiers peut avancer dès que la fiche entreprise est disponible.

## 1. Tester une facture sans créer de compte

Depuis `/`, le visiteur ouvre `/simulateur`, consulte les règles du MVP et vérifie une facture. Le premier moteur côté API couvre l’autoliquidation en privé, les références Chorus en public et la retenue lorsqu’elle est activée.

- [x] Pour 12 000 € HT avec retenue activée, saisir 500 €. Le rapport explique l’écart et indique 600 € attendus. Corriger la valeur et vérifier que l’anomalie disparaît.
- [x] Changer de type de marché et vérifier que seules les règles applicables se déclenchent.
- [x] Afficher les contrôles non effectués faute de dossier ou d’historique. Aucune simulation n’est enregistrée.

**Livraison technique** — `GET /api/public/regles`, `POST /api/public/simuler-facture`, contrats partagés et tests du moteur. Vérifier le lancement du socle et mettre en place GitHub Actions sur les push et pull requests vers `main` avec restauration, compilation Release, formatage et tests.

## 2. Se connecter et gérer sa propre entreprise

Le sous-traitant se connecte via Keycloak, ouvre sa fiche dans `/coffre-fort`, renseigne son entreprise et retrouve ses modifications après déconnexion.

- [x] Enregistrer une fiche, redémarrer l’application et retrouver les données. Refuser un SIRET invalide ou déjà attribué à une autre entreprise.
- [x] Se connecter avec deux comptes de sous-traitants et vérifier que chacun lit et modifie uniquement sa fiche. L’API détermine le propriétaire à partir du `sub` Keycloak.
- [x] Vérifier la connexion et la déconnexion réelles, puis le refus côté API d’un appel anonyme (401) ou sans le rôle requis (403).

### Étapes de réalisation

Chaque étape se termine par une vérification courte. L’accueil, le simulateur et les règles restent accessibles sans connexion pendant toute l’itération.

- [x] **2.1 — Dessiner le parcours « Mon entreprise ».** Première visite, fiche exemple et saisie temporaire. Le menu latéral se réduit sur ordinateur et s’ouvre à la demande sur mobile. L’aperçu est désormais accessible après connexion sur `/coffre-fort`.
- [x] **2.2 — Préparer les identités de démonstration.** Le [realm de développement](../src/AppHost/Keycloak/batipass-realm.json) définit le client Web, l’audience de l’API et les trois profils. Le flux Authorization Code avec PKCE a été testé sur une instance HTTPS isolée de Keycloak 26.6.4 avec des mots de passe temporaires de test. Le [guide de configuration](../README.md#identités-de-démonstration-keycloak) décrit la préparation locale et le cas d’un realm déjà importé.
- [x] **2.3 — Entrer et sortir de l’espace privé.** Intégrer la connexion OpenID Connect et la session Web. Tester le retour vers `/coffre-fort` après connexion, le refus pour un compte uniquement contrôleur et la déconnexion locale et Keycloak. Vérifier qu’ouvrir à nouveau la page privée demande une connexion.
- [x] **2.4 — Conserver les entreprises dans PostgreSQL.** Aspire utilise PostgreSQL et Npgsql. La migration EF Core impose un SIRET unique et une seule fiche par propriétaire. Après redémarrage le 19 décembre, PostgreSQL contient une fiche pour Camille et aucune pour Nabil.
- [x] **2.5 — Afficher la bonne fiche.** Relier Blazor à `GET /api/entreprise/moi` avec le jeton d’accès. L’API vérifie l’émetteur, l’audience et le rôle, puis déduit le propriétaire du `sub`. Montrer la fiche du premier compte et l’invitation à créer celle du second. Distinguer une fiche absente d’un service indisponible.
- [x] **2.6 — Créer et modifier sa fiche.** Le formulaire transmet la raison sociale et le SIRET à `PUT /api/entreprise/moi`. L’API accepte les espaces, vérifie les 14 chiffres et la clé de Luhn (400), puis refuse un SIRET déjà attribué (409). Les erreurs conservent la saisie. La confirmation suit la sauvegarde en base.
- [x] **2.7 — Rejouer le parcours complet.** Automatiser les tests de validation, de droits (401 et 403) et d’isolation des entreprises. Refaire la démonstration avec Keycloak sur ordinateur et mobile, vérifier le simulateur public, puis mettre à jour le README pour Aspire et le lancement manuel.

**Démonstration de fin d’itération** — Ouvrir la fiche du premier sous-traitant. Passer au second compte, essayer le SIRET déjà pris, le corriger et enregistrer. Se reconnecter pour retrouver la nouvelle fiche, puis revenir au premier compte pour vérifier que ses données sont intactes.

Le dépôt de justificatifs commencera en itération 3. La file de validation du contrôleur arrivera en itération 4.

## 3. Repérer et renouveler une pièce expirée

Dans `/coffre-fort`, le sous-traitant suit ses pièces URSSAF, Kbis, décennale et CIBTP. Il dépose un nouveau fichier avec sa référence et ses dates.

- [x] Distinguer une pièce valide, proche de l’échéance ou expirée. Tester les limites à 30 jours, à 29 jours, le jour de l’expiration et le lendemain.
- [x] Renouveler une attestation validée mais expirée. Afficher la nouvelle pièce en attente et conserver l’ancienne dans l’historique.
- [x] Refuser des dates incohérentes et vérifier qu’un autre sous-traitant ne peut ni consulter ni récupérer le fichier.

**Livraison technique** — `GET/POST /api/documents`, table `DocumentsVigilance`, stockage privé des fichiers et calcul de validité indépendant de la décision du contrôleur.

### Étapes de réalisation

- [x] **3.1 — Consulter les échéances.** Depuis « Mes justificatifs » sur `/coffre-fort/documents`, filtrer les quatre pièces du scénario du 14 décembre 2026. Déplier une ligne pour voir la référence et la date d’émission. L’aperçu commun aux sous-traitants utilise des données fictives.
- [x] **3.2 — Relier les pièces à leur entreprise.** Ajouter le modèle EF Core, la migration et `GET /api/documents`, filtré par le `sub` du propriétaire. Préparer le répertoire privé configurable hors du Web. Vérifier la relation et l’isolation entre comptes par tests.
- [x] **3.3 — Déposer et consulter un PDF.** Contrôler le format PDF, la limite de 10 Mo et les droits du propriétaire pour chaque opération.
- [x] **3.4 — Calculer les échéances.** Utiliser les dates réelles et tester les quatre limites du scénario.
- [x] **3.5 — Renouveler une pièce.** Déposer une nouvelle attestation et conserver la précédente dans l’historique.

**Validation automatisée** — Tests Release de dépôt, lecture privée, cloisonnement entre comptes, signature PDF, taille maximale, dates et limites d’échéance. Le stockage utilise un identifiant serveur aléatoire et reste hors du contenu statique. La migration n’a pas encore été appliquée au PostgreSQL local.

## 4. Faire examiner une pièce et obtenir une décision

Sur `/admin/validation`, le contrôleur repère les entreprises à risque, ouvre une pièce en attente et rend une décision. Le sous-traitant en prend connaissance dans son coffre.

- [x] Afficher les justificatifs en attente et leurs données d’entreprise. Permettre au contrôleur de consulter le justificatif.
- [x] Refuser une pièce avec motif obligatoire, rendre le motif visible dans le coffre et interdire une nouvelle décision sur la pièce.
- [x] Vérifier qu’un sous-traitant ne peut ni ouvrir la page d’administration ni rendre une décision par appel direct à l’API.

**Livraison technique** — `GET /api/admin/dossiers`, `GET /api/admin/documents/{id}/fichier` et `PATCH /api/admin/documents/{id}/decision`. Le refus requiert un motif et une pièce examinée ne peut pas être redécidée.

**Validation automatisée** — Tests Release couvrant la file, l’accès contrôleur au PDF, le motif obligatoire, la transition de statut, le motif exposé au sous-traitant et l’interdiction d’une seconde décision. La démonstration avec les services locaux reste à rejouer après application de la migration.

**Premier jalon de démonstration avec les deux rôles.** Le parcours de renouvellement et de validation peut déjà être joué sans chantier ni facture enregistrée.

## 5. Créer et retrouver un chantier

Depuis `/chantiers`, le sous-traitant crée un chantier et ouvre sa fiche sur `/chantiers/{id}`.

- [x] Créer un marché privé puis le modifier en public. Relire le client, son SIRET, le montant HT et les paramètres via l’API.
- [x] Vérifier le SIRET du client et le montant. Les références Chorus restent modifiables avant les itérations d’audit.
- [x] Vérifier qu’un chantier de la seconde entreprise reste inaccessible, même en utilisant directement son identifiant.

**Livraison technique** — Table `Chantiers`, `GET/POST /api/chantiers` et `GET/PUT /api/chantiers/{id}`. Les écritures et lectures sont limitées à l’entreprise propriétaire.

**Validation automatisée** — Tests Release couvrant création, liste, modification, validation des données et refus d’accès à un chantier d’une autre entreprise. Le parcours avec PostgreSQL local reste à rejouer après application de la migration.

## 6. Comprendre et corriger une situation bloquée

Le sous-traitant soumet une situation depuis le chantier. L’API réutilise le moteur du simulateur et ajoute les contrôles qui nécessitent les pièces, le client et l’historique du chantier.

- [x] Obtenir un rapport avec verdict, sévérité, explication et action corrective. Couvrir les six familles de règles du [README](../README.md#règles-daudit-prévues).
- [x] Soumettre une situation à 40 % après une situation conforme à 20 %. Corriger une erreur de retenue et relancer à 40 % sans créer de faux blocage d’avancement.
- [x] Vérifier la couverture des pièces à la date de facturation. Retrouver les rapports après rechargement, y compris les tentatives bloquées.

**Livraison technique** — Tables `FacturesSituations` et `AnomaliesAudit`, `POST /api/chantiers/{id}/factures/auditer` et lecture de l’historique dans le détail du chantier. Distinguer une saisie invalide (400 sans écriture) d’une situation recevable dont l’audit révèle un blocage (rapport enregistré).

**Vérification du 19 décembre** — Tests API des deux marchés et du cloisonnement. Chrome et PostgreSQL ont confirmé le parcours privé, le blocage URSSAF puis la correction de la retenue à 40 %. L’historique est disponible sur `GET /api/chantiers/{id}/factures`.

**Règle appliquée** — Seule la dernière situation conforme sert de référence pour l’avancement. Une tentative bloquée reste consultable et peut être corrigée au même pourcentage.

**Évolution contractuelle I6.1–I6.2** — Le diagnostic conserve les clauses applicables avec chaque situation. La retenue suit le taux de chantier (0 à 5 %), sauf substitution par une caution. L’autoliquidation et le contrôle décennal dépendent des clauses déclarées; la vigilance URSSAF s’appuie sur le montant, la signature et les échéances semestrielles. Les pièces, l’identité et les références Chorus non vérifiées en source officielle sont des points « À vérifier », pas des blocages. Le simulateur public conserve ses hypothèses pédagogiques.

## 7. Préparer et imprimer le dossier

Depuis le chantier, le sous-traitant ouvre une synthèse préparatoire et l’imprime depuis son navigateur. Elle ne constitue pas le formulaire DC4 officiel.

- [x] Regrouper l’identité de l’entreprise, le chantier et l’état de chaque type de pièce. Signaler les justificatifs manquants, expirés, en attente ou refusés.
- [x] Vérifier par test API que le propriétaire reçoit sa synthèse et qu’une autre entreprise reçoit 404.
- [x] Vérifier le rendu d’impression Chrome connecté, sans menus ni boutons : PDF généré sur trois pages et examiné. L’aperçu interactif n’a pas été ouvert.
- [x] Rejouer le parcours sur une copie isolée avec volumes et stockage documentaire neufs : simulation, dépôt et validation, chantiers privé et public, correction des diagnostics et synthèse. Configuration Keycloak et ports adaptés à l’isolation; ce n’est pas un test sur un nouveau poste.

**Livraison technique** — `GET /api/chantiers/{id}/synthese`, route authentifiée et cloisonnée, vue `/chantiers/{id}/synthese` et styles d’impression. La page précise qu’il s’agit d’une synthèse préparatoire, pas du formulaire DC4 officiel. L’envoi à une plateforme de facturation et l’OCR restent hors périmètre.

## Vérifications communes et remise

À chaque itération, tester le parcours nominal et au moins un échec depuis l’interface et l’API. Pour les données privées, vérifier aussi les droits d’accès. Mettre à jour les données de démonstration, les migrations et le README à mesure que le parcours évolue.

Pour la présentation du 14 décembre 2026, prévoir cinq minutes de pitch et cinq minutes de démonstration. Choisir le dernier parcours réellement validé. Le scénario complet suit une facture de 12 000 € HT, une attestation expirée, son renouvellement et sa validation, puis la correction de la retenue et l’impression du dossier.

Pour la remise du 21 décembre 2026, vérifier le dépôt GitHub public, la CI, l’absence de secrets versionnés, la procédure de lancement et les accès de démonstration. Rejouer le scénario avec deux entreprises, les deux rôles et les deux types de marchés.
