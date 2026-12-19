# Sous-traitance BTP en France — revue du 19 décembre 2026

Cette note propose des évolutions pour I6. Les contrôles actuels sont pédagogiques. Distinguer une erreur de facture, un justificatif à renouveler et une condition de paiement à confirmer. Afficher « À vérifier » quand il manque une information. Réserver « Bloqué » à un obstacle identifié pour une étape précise. Conserver la règle et ses paramètres avec le diagnostic.

## Vérification manuelle de la version actuelle

Sur le chantier Démo I6 de Camille, vérifier que les cinq essais sont visibles et que la dernière situation conforme affiche 40 %. Pour garder la démo intacte, créer un autre marché privé de 60 000 € HT avec retenue active à 5 %. Utiliser la date du 14 décembre 2026 et 12 000 € HT par situation. Saisir une TVA de 0 et cocher la mention.

1. À 20 %, saisir 600 € de retenue. Attendre un verdict conforme.
2. À 40 %, saisir 500 €. Vérifier que le rapport demande 600 € et que la référence reste à 20 %.
3. Corriger la retenue seule. Vérifier que 40 % passe et que les trois rapports restent après actualisation.
4. Rejouer 40 %. Attendre un blocage d’avancement. Tester ensuite 60 % au 12 décembre 2026, date entre deux attestations de Camille. Vérifier le blocage URSSAF.
5. Les données de démonstration sont fictives. Comparer l’identité du PDF et celle de Camille illustre une limite de la validation actuelle.

## Évolutions proposées et cas à tester

Le premier ajustement contractuel applique le taux de retenue configuré sur le chantier au montant HT de chaque situation. Le simulateur public, qui ne dispose pas de contrat, garde son hypothèse pédagogique de 5 %. Le taux utilisé est conservé dans le diagnostic pour expliquer les anciens essais après une modification du chantier.

| Sujet | Comportement attendu | Test de recette et source |
| --- | --- | --- |
| Vigilance | Pour un contrat d’au moins 5 000 € HT, suivre le contrôle par le donneur d’ordre à la signature puis tous les six mois jusqu’au terme. Distinguer dépôt, identité de l’entreprise et contrôle d’authenticité. Une alerte documentaire ne démontre pas à elle seule une facture irrégulière. | Comparer 4 999 € et 5 000 €, puis un contrat de 6 000 € fractionné en trois factures. [Service Public](https://entreprendre.service-public.gouv.fr/vosdroits/F31422) |
| Assurance | Le sous-traitant sans lien direct avec le maître d’ouvrage est exclu de la garantie décennale légale. Vérifier les exigences du contrat et les activités couvertes. Pour le constructeur soumis à l’obligation, vérifier notamment la couverture à l’ouverture du chantier. | Tester un sous-traitant avec puis sans clause d’assurance. [Service Public](https://entreprendre.service-public.gouv.fr/vosdroits/F2034) |
| Retenue | Pour les conventions relevant de la loi de 1971, vérifier la clause, la base de calcul, le taux convenu plafonné à 5 % et la caution de substitution. Distinguer le contrat de sous-traitance du marché principal. | Sur une base convenue de 12 000 €, attendre 360 € à 3 %, 600 € à 5 %, aucune retenue sans clause. [Article 1](https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000039280616) et [article 4](https://www.legifrance.gouv.fr/loda/article_lc/LEGIARTI000006474240) |
| TVA | Identifier les travaux immobiliers concernés, le preneur assujetti et le régime fiscal du prestataire. L’autoliquidation s’applique aussi à certains marchés publics. La facture est établie sans TVA collectée avec mention d’autoliquidation. Distinguer la franchise en base. | Comparer travaux éligibles privés, publics avec paiement direct et sous-traitant en franchise. [BOFiP](https://bofip.impots.gouv.fr/bofip/15082-PGP.html/identifiant%3DBOI-RES-TVA-000269-20260909) |
| Chorus Pro | Consulter les paramètres de la structure destinataire avant de réclamer les références. | Tester aucune référence, une seule, les deux et un destinataire inconnu. [Annuaire Chorus Pro](https://portail.chorus-pro.gouv.fr/aife_documentation?id=kb_article_view&sys_kb_id=016abdb593802a50eed9bd7a6aba1067) |
| Identité | Vérifier l’établissement, son activité administrative et la cohérence avec les pièces. Un contrôle de clé ne confirme pas l’existence de l’établissement. | Prévoir un résultat indéterminé si la recherche est indisponible. [Annuaire des entreprises](https://entreprendre.service-public.gouv.fr/vosdroits/R60912) |
| Situation de travaux | Distinguer avancement, montant cumulé et montant de la période. La progression stricte est une hypothèse du MVP. Prévoir un traitement des avenants, rectifications et avoirs avant tout blocage automatique. | À prix fixe sans ajustement, passer de 20 à 40 % sur 60 000 € donne 12 000 € de période et 24 000 € de cumul. Tester un cumul facturé deux fois. Hypothèse métier à confirmer auprès d’un professionnel. |

## Contrôles complémentaires avant la synthèse

- Marché public. Distinguer titulaire, acheteur et sous-traitant. Suivre la déclaration DC4, l’acceptation, l’agrément des conditions de paiement et l’éligibilité au paiement direct du sous-traitant de premier rang. En règle générale, seuil de 600 € TTC, sous réserve des exceptions. [Service Public](https://entreprendre.service-public.gouv.fr/vosdroits/F32137)
- Marché privé. Vérifier, lorsque le régime s’applique, la garantie des sommes dues au sous-traitant par caution ou délégation de paiement. La distinguer de la retenue sur travaux. [Loi de 1975, article 14](https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000032043129)
- Facture. Distinguer simulation, projet et facture émise. Pour la facture émise, contrôler notamment numéro, dates, parties, prestations, montants, régime de TVA, échéance, pénalités et indemnité de recouvrement entre professionnels. Plusieurs mentions restent hors de portée avec le formulaire actuel. [Service Public](https://entreprendre.service-public.gouv.fr/vosdroits/F31808)

Pour limiter la saisie, conserver les paramètres au niveau entreprise ou chantier et demander uniquement les données propres à la situation lors du diagnostic. Faire confirmer les hypothèses contractuelles sur des exemples anonymisés avant usage professionnel.

## Priorités proposées après I7

Ordre provisoire à confirmer avec un professionnel du BTP et, pour les règles juridiques et fiscales, un spécialiste compétent. Il ne constitue pas une validation de conformité.

1. **Situations et corrections.** Clarifier la différence entre montant de période et montant cumulé, puis traiter les avenants, les avoirs et les reprises. Définir les cas de double facturation avant de créer un blocage automatique.
2. **Paiement et acteurs du contrat.** Distinguer titulaire, donneur d’ordre et acheteur; documenter l’acceptation, le DC4 et le paiement direct en public, ainsi que les garanties de paiement en privé, séparément de la retenue.
3. **TVA et clauses.** Préciser les critères d’autoliquidation et de franchise ainsi que la base de retenue et la caution. Conserver « À vérifier » lorsque les faits nécessaires manquent.
4. **Vérifications externes.** Étudier la confirmation de l’identité, des attestations et des paramètres Chorus auprès des sources compétentes, avec un résultat indéterminé lorsque la source est indisponible.

Pour chaque sujet : décrire des exemples anonymisés, les données disponibles, le résultat attendu et les limites, puis les valider avant implémentation.
