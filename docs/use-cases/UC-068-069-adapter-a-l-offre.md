# UC-068 et UC-069 : adapter vraiment son CV à une offre

**Statut** : écrit le 2026-12-24 ; maquettes, parcours et prix validés par le user le même jour (7 écrans, https://claude.ai/artifact/TtAkhZyjeiADx8wvcGFYXK). Mode light.
**Module** : `Cv`
**Exigence PRD** : CVA-01, CVA-03, OFF-05, R3, R5, R6, R7, R8
**Coût en crédits** : UC-068 gratuit ; UC-069 inchangé (3 crédits, 4 avec la lettre)
**Périmètre critique** : oui (prompts et sorties IA, crédits, propriété des données)
**Remplace** : UC-054 R4 (conseils) et UC-060 R3, R5, R6. Le reste de UC-060 ne change pas.

## Pourquoi

Mesuré le 2026-12-24 sur 4 CV adaptés réels : titre, résumé et score inchangés 4 fois sur 4, missions identiques 3 fois sur 4, compétences reformulées ou traduites supprimées, projets, langues et engagements jamais touchés, 3 crédits débités quand même.

# Partie 1 : métier

## UC-068 Préciser ce que l'offre demande

**En tant que** candidat, **je veux** dire ce que j'ai déjà fait parmi ce que l'offre demande, **pour** que mon CV adapté en parle.

| # | Règle | Exemple |
|---|---|---|
| R1 | L'offre prête est comparée au CV global : 1 à 8 demandes, chacune trouvée (avec l'endroit du CV) ou à préciser. Gratuit. | « Saisie des factures : Cabinet Mbarga » |
| R2 | Une demande n'est « trouvée » que si l'IA cite une ligne qui existe dans le CV. | |
| R3 | 6 questions au plus. Trois réponses : Oui, souvent ; Oui, un peu ; Jamais. Pour un oui : où (un poste du CV, ou ailleurs). | |
| R4 | Le candidat voit la phrase exacte qui entrera dans son CV avant de l'enregistrer. | « Préparation des déclarations de TVA » |
| R5 | Un oui ajoute la phrase au poste choisi et la compétence au **CV global** : elle ne sera pas redemandée. « Un peu » donne une phrase d'aide, pas de responsabilité. | « Participation aux déclarations de TVA » |
| R6 | Jamais : rien n'est écrit, et le CV adapté n'en parlera pas. | « Toujours absent : la paie » |
| R7 | Répondre est facultatif. | « Adapter sans répondre » |
| R8 | Moins d'une demande sur trois trouvée, et au moins trois à préciser : l'écran prévient avant tout débit que l'offre est loin du CV. | |
| R9 | Comparaison impossible (IA en panne) : l'écran revient au score par mots de UC-054, et on peut toujours adapter. | |
| R10 | L'offre ou le CV change : la comparaison se refait. | |

## UC-069 Adapter tout le CV

| # | Règle | Exemple |
|---|---|---|
| R1 | Toutes les parties sont traitées : titre visé, résumé, missions, compétences, diplômes, projets, langues, engagements, centres d'intérêt. | |
| R2 | Titre visé = le poste de l'offre. Un résumé est toujours écrit, à partir des faits du CV. | |
| R3 | Chaque ligne écrite cite les lignes du CV dont elle vient. Sans source réelle, elle est écartée. | |
| R4 | Un nombre, un sigle ou une adresse absents de la source, ou une demande que le candidat n'a pas confirmée, font garder le texte d'origine de **cette ligne**, pas de tout le poste. | |
| R5 | Une relecture séparée compare chaque ligne à sa source et corrige ce qui dépasse. | |
| R6 | Rien ne disparaît : une ligne ou une compétence non reprise reste, à la fin. L'ordre des postes ne change pas. | |
| R7 | Une compétence reformulée ou traduite est gardée. 5 compétences au plus peuvent être tirées des missions. | « factures clients » donne « Facturation » |
| R8 | Titre et résumé inchangés, ou ni mission ni compétence changée : nouvelle tentative, puis crédits rendus (`TAILORING_UNCHANGED`). | |
| R9 | L'écran montre l'avancement réel (Profil, Parcours, Atouts, Relecture) . Le texte ne se lit qu'une fois le CV prêt et payé : les changements se dévoilent alors, partie par partie. On peut quitter la page et revenir. Supprimer pendant l'écriture est refusé (`TAILORED_CV_NOT_READY`). | |
| R10 | Le résultat montre le score avant et après, les changements avec leur raison, et ce qui manque encore. | |
| R11 | Chaque changement peut être refusé (« Garder l'ancien »), gratuitement. | |

## Hors périmètre

Les CV adaptés avant cette version gardent leur écran sans liste de changements.

# Partie 2 : technique

## Agrégats et tables

`OfferComparison` (racine, id = offre) : demandes et réponses. Statut déduit : `none`, `comparing`, `ready`, `outdated` (empreinte différente), `failed`.

| Table | Colonnes | Clé |
|---|---|---|
| `offer_comparisons` | offer_id, user_id, job_id, source_hash, demands (jsonb), requested_at, version | offer_id |
| `offer_answers` | offer_id, demand, user_id, level, place, statement, answered_at | (offer_id, demand) |
| `tailored_cv_completed_steps` | tailored_cv_id, step, user_id, completed_at | (tailored_cv_id, step) ; sans texte, effacé à l'enregistrement du CV |
| `tailored_cv_sources` | tailored_cv_id, user_id, document (jsonb), schema_version, changes (jsonb), created_at | tailored_cv_id ; le CV global au moment de l'adaptation et la liste des changements |

`jsonb` : lecture d'une offre (`demands`) et contenu de CV (les autres), cas permis.

UC-067 lit `tailored_cv_sources` : seul ce qui a été ajouté au CV global **depuis** l'adaptation est proposé, sinon une compétence reformulée paraîtrait manquante.

## Contrat

| Route | Réponse | Erreurs |
|---|---|---|
| `POST /me/job-offers/{id}/comparison` `{ language }` | 202 | 404 offre, CV ; 422 `JOB_OFFER_NOT_READY`, `OFFER_COMPARISON_DAILY_LIMIT` (40 sur 24 h) ; 429 |
| `GET /me/job-offers/{id}/comparison` | `{ status, demands[], answers[], places[], isFar }` | 404 |
| `PUT /me/job-offers/{id}/answers` `{ answers[] }` | 200 | 404 ; 409 `OFFER_COMPARISON_OUTDATED` (CV, offre ou phrase affichée changés) ; 422 `OFFER_ANSWERS_INVALID` |
| `GET /me/tailored-cvs/{id}` | ajoute `progress` (étapes seulement), `original`, `changes[]` | inchangées |

## IA

Port `ICvAssistant` : `Compare`, `TailorProfile`, `TailorLines` (missions, puis atouts), `CheckLines`. `Tailor` disparaît. Consignes `cv-assistant/v3`. Le nom, le téléphone, l'e-mail et la date de naissance ne partent plus au fournisseur pour ces appels. Les règles R3 à R8 vivent dans le domaine (`TailoringRules`, `TailoringGuard`).

Une réponse est redemandée une fois si elle revient sans accents, dans la mauvaise langue, ou si une mission perd son chiffre. Contrôle sur de vrais modèles, données fictives : `TailoringEvaluation` (test explicite).

## Sécurité (audit du 2026-12-24, 1 critique, 1 élevé et 6 moyens, tous corrigés)

- Aucun texte adapté n'est lisible avant le débit : sinon, lire puis faire échouer la tâche donnait un CV gratuit.
- L'offre est un texte non fiable : ni lien, ni numéro, ni phrase longue dans un libellé ; le titre et les phrases ne citent aucun nom propre absent du CV ; la relecture ne voit pas l'annonce.
- Chaque réponse porte la phrase lue par le candidat ; une autre phrase est refusée (409).
- « Jamais » vaut aussi pendant une nouvelle comparaison ; une phrase retirée du CV ne revient pas.
- Les tâches payées passent avant les tâches gratuites.

## Front

`cvs/infra/ui` : `tailor-offer` (offre comparée), `offer-questions-page`, `tailored-cv-page` (direct, puis résultat), `tailoring-changes-page`. Règles pures et testées : `models/OfferComparison.ts`, `models/Tailoring.ts`. « Garder l'ancien » passe par `PUT /me/tailored-cvs/{id}/document`.
