# UC-094 et UC-095 : un score juste, calculé sur de vraies preuves

**Statut** : terminé le 2026-12-25 (back et front, mode light). Métier et écrans validés par le user le même jour (maquettes 1 à 6).
**Module** : `JobOffers` (UC-094) et `Cv` (UC-095). **Remplace** le calcul de UC-054 (score face à une offre) et celui de UC-035 (score du CV global).
**Demande du user (2026-12-25)** : « le score n'est vraiment pas bien calculé, l'IA doit vraiment bien calculer cela, même pour le CV adapté, en fonction des vraies informations ».
**Coût en crédits** : gratuit. **Périmètre critique** : oui (sortie IA, texte d'offre non fiable, contenu du CV envoyé à un fournisseur).

- **UC-094** : en tant que candidat, je veux savoir ce que mon CV prouve face à une offre, pour décider de postuler et savoir quoi corriger.
- **UC-095** : en tant que candidat, je veux savoir ce que vaut mon CV global, pour corriger ce qui le rend faible.

## Pourquoi

Aujourd'hui, deux règles sans IA donnent le score :

- **Face à une offre** (`JobOfferMatch`) : on compte les mots de l'offre présents dans le CV. Recopier les mots suffit, dire la même chose autrement ne compte pas, et les années et le diplôme sont ignorés.
- **CV global** (`CvScore`) : on compte les champs remplis. Un CV rempli de « azerty » a 100.

Essai du 2026-12-25 sur le vrai modèle (`gemini-3.5-flash-lite`), avec des CV fictifs :

| CV et offre | Score actuel | Nouveau score |
|---|---|---|
| Aide-comptable, offre qui demande un BTS et 2 ans | 50 | **64** |
| Le même CV, offre qui demande un Master et 10 ans | 50 | **39** |
| Un cuisinier qui recopie les 4 compétences de l'offre | 100 | **15** |
| Les mêmes compétences, dites avec d'autres mots | 10 | **78** |
| On change seulement le titre du CV | 60 | **64** (inchangé) |
| Aide-comptable, CV adapté | non mesuré | **68** (64 avant) |
| Infirmière de 8 ans, offre aux urgences, puis CV adapté | non mesuré | **72**, puis **78** |

| CV global | Score actuel | Nouveau score |
|---|---|---|
| Rempli de « azerty » | 100 | **16** |
| Infirmière, 8 ans d'expérience | 70 | **90** |
| Aide-comptable, résumé creux, « Faire les factures » | non mesuré | **59** |
| CV vague | non mesuré | **44** |
| Chauffeur, CV précis | non mesuré | **95** |

Une analyse complète a pris de 4 à 6 secondes, pour environ 400 jetons lus et 260 écrits par appel.

# Partie 1 : métier

## UC-094, face à une offre

| # | Règle | Exemple |
|---|---|---|
| R1 | L'IA lit l'offre **une seule fois** et en tire une grille : 5 à 10 demandes (mission, outil, langue), chacune essentielle ou « un plus », les années demandées, le diplôme demandé. La grille ne change plus, sauf si le candidat corrige la fiche de l'offre. | |
| R2 | Pour chaque demande, l'IA montre **la ligne du CV** qui la prouve. Sans ligne, la demande est absente. | « Rapprochements bancaires mensuels » |
| R3 | Quatre niveaux. **Prouvé** : une mission le montre, avec les mots de l'offre (1). **Dit autrement** : une mission le montre, avec d'autres mots (0,7). **Seulement cité** : écrit dans les compétences, sans mission (0,4). **Absent** (0). | Excel dans les compétences : seulement cité |
| R4 | L'IA juge, **le code calcule** : demandes 70 points (une demande essentielle pèse 3 fois un plus), expérience 20, diplôme 10. Ce que l'offre ne demande pas ne compte pas, et le reste est ramené sur 100. | |
| R5 | Les années se calculent avec les dates des postes du même métier, sans compter deux fois deux postes simultanés. | janvier 2022 à juin 2024 : 2 ans et demi |
| R6 | Recopier les mots de l'offre ne donne pas un bon score. | le cuisinier : 15 |
| R7 | Avant et après l'adaptation, c'est **la même grille**. Une demande déjà prouvée ne baisse pas si sa ligne est toujours là. | 64, puis 68 |
| R8 | Ce qui est absent reste absent : on ne l'ajoute pas au CV, on demande au candidat s'il l'a fait (UC-068). | « Paie » |
| R9 | IA en panne : on dit « Score à venir » avec un bouton « Réessayer ». Jamais un faux nombre. L'adaptation reste possible. | |
| R10 | Un score déjà enregistré avec l'ancienne règle est recalculé quand le candidat rouvre l'offre ou le CV adapté. | |

## UC-095, le CV global

| # | Règle | Exemple |
|---|---|---|
| R11 | Neuf parties sur 100 : contact 10, titre 10, résumé 15, missions 30, chiffres et outils 10, dates 5, diplôme 5, compétences 10, langue écrite 5. | |
| R12 | L'IA signale chaque ligne faible et dit pourquoi : trop vague, sans sens, faute, en double. | « Faire les factures » : trop vague |
| R13 | Chaque ligne signalée ouvre directement le bon endroit de l'éditeur. L'IA n'écrit rien à la place du candidat. | |
| R14 | Le score se recalcule quand le CV a changé et qu'il est enregistré, pas à chaque lettre tapée. | |
| R15 | Un candidat ne perd pas de points pour ce qui n'existe pas dans son pays, ni pour une photo absente. | |

## Limites

- Recalcul gratuit, 20 par jour et par personne. Au-delà : le dernier score reste affiché avec sa date.
- Pas dans ce cas d'usage : comparer deux CV, conseils pour l'entretien, choisir une offre à la place du candidat.

## Scénarios

1. **R2, R6** : étant donné un cuisinier qui a écrit « Sage, Excel, Fiscalité, Paie » dans ses compétences, quand il ouvre une offre d'assistant comptable, alors le score est sous 30 et les missions sont absentes.
2. **R3** : étant donné « Factures clients sur Sage », quand l'offre demande « Saisir les factures », alors la demande est « Dit autrement » et la ligne est montrée.
3. **R4, R5** : étant donné deux ans et demi d'expérience, quand l'offre demande 10 ans et un Master, alors le score est plus bas que pour l'offre qui demande 2 ans et un BTS.
4. **R7** : étant donné un CV adapté qui dit « Saisie des factures », quand le score se recalcule, alors il ne baisse pas et on montre ce qui l'a fait monter.
5. **R9** : étant donné une IA qui ne répond pas, quand le candidat ouvre l'offre, alors il lit « Score à venir » et peut réessayer.
6. **R12** : étant donné un CV rempli de « azerty », quand il est enregistré, alors le score est sous 30 et ces lignes sont signalées.

# Partie 2 : technique

| Élément | Choix proposé |
|---|---|
| Domaine | `OfferGrid` (demandes, années, diplôme), `OfferVerdicts` (niveau et lignes citées), `OfferScore.Compute(grille, verdicts, cv)` et `CvQualityScore.Compute(...)` : fonctions pures, testées sans IA. `JobOfferMatch` et `CvScore` disparaissent |
| IA | deux méthodes sur `ICvAssistant` : lire la grille, juger le CV. Le CV part en lignes numérotées, **sans nom, téléphone, adresse ni e-mail**. Une ligne citée qui n'existe pas annule la preuve |
| Tables | `job_offer_grids` et `offer_scores` (7 colonnes au plus, `user_id`, empreinte du contenu du CV, `computed_at`), `cv_quality_scores`. Les anciens scores restent en base jusqu'au recalcul |
| Routes | `GET /job-offers/{id}/score`, `GET /me/cv/score`, et `POST` sur les mêmes pour recalculer. 429 au-delà de la limite, 503 `AI_UNAVAILABLE` |
| Moment | la grille se crée avec la lecture de l'offre ; le score du CV adapté, dans la tâche d'adaptation ; le score du CV global, à l'enregistrement |
| Sécurité | le texte de l'offre et du CV est une donnée, jamais une consigne : comme le code calcule, une consigne cachée ne peut pas imposer un nombre. Audit `backend-security` obligatoire |
| Essais | `ScoreEvaluation` (lancé à la main, sur le vrai modèle) reprend les 13 cas ci-dessus et échoue si l'ordre change |

## Questions ouvertes

| Question | Recommandation | Réponse du user |
|---|---|---|
| Q1. Le score reste gratuit ? | Oui : c'est lui qui donne envie d'adapter le CV | oui (2026-12-25) |
| Q2. IA en panne : « Score à venir », ou l'ancien calcul en secours ? | « Score à venir » : un faux nombre fait perdre confiance | « Score à venir » (2026-12-25) |
