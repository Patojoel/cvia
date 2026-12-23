# UC-062 à UC-067 Lettre, CV sans CV global, modifier, versions (étape 2 du cœur IA)

Partie métier rédigée le 2026-12-23 d'après les réponses du user ; maquettes « Étape 7 » de la page de design du module CV, à valider. Mode light, sans agents. PRD : CVA-02, CVA-04, EDIT-01 à EDIT-05, R3, R4 (§ CV adaptés), §5.

## Découpage

| N° | Cas d'usage | PRD | Crédits |
|---|---|---|---|
| UC-062 | Écrire la lettre de motivation d'un CV adapté | CVA-04 | 2 ; 4 au total avec le CV adapté si demandée au lancement |
| UC-063 | Créer son CV depuis une offre, sans CV global | CVA-02 | 4, débités à la fin |
| UC-064 | Modifier un CV adapté, à la main ou par une consigne à l'IA | EDIT-01, EDIT-02 | 0 à la main ; 1 par consigne |
| UC-065 | Voir les versions d'un CV adapté et revenir à l'une d'elles | EDIT-03 | 0 |
| UC-066 | Remonter au CV global un élément nouveau d'un CV adapté | EDIT-04 | 0 |
| UC-067 | Reporter dans ses CV adaptés les changements du CV global | EDIT-05 | 0 |

## Partie 1 : métier

### UC-062 Lettre de motivation

En tant que candidat, je veux une lettre de motivation tirée de mon CV adapté et de l'offre, pour postuler sans l'écrire moi-même.

| Règle | Énoncé | Exemple |
|---|---|---|
| R1 | La lettre part d'un CV adapté **prêt** et de la fiche de son offre. Elle ne contient que des faits du CV adapté (anti-invention, comme UC-060). | Le CV ne cite pas SAP : la lettre non plus. |
| R2 | Prix : 2 crédits. Demandée au lancement du CV adapté (case « Avec la lettre »), le tout coûte 4 crédits au lieu de 5. | Solde 4 : CV et lettre ensemble, possible ; séparément, non. |
| R3 | Ton choisi avant l'écriture : formel, administratif ou moderne. Formel par défaut. | Concours de la fonction publique : administratif. |
| R4 | Une lettre par CV adapté. En écrire une nouvelle (autre ton) coûte 2 crédits et la remplace ; l'ancienne reste dans les versions. | |
| R5 | La langue de la lettre est celle du CV adapté. | |
| R6 | La lettre se modifie à la main, gratuitement ; elle se copie, se télécharge en PDF et en Word, se partage (WhatsApp par la feuille de partage). | |
| R7 | En-tête : coordonnées de l'identité du CV adapté, entreprise et lieu de l'offre, date du jour. | |
| R8 | La lettre ne change pas quand son CV adapté change. | |
| R9 | Échec de l'écriture : une nouvelle tentative, puis crédits rendus (même pipeline que UC-060). Échec de la lettre seule dans l'option groupée : le CV adapté est gardé et 1 crédit rendu. | |

Refus : CV adapté absent ou d'un autre (404) ; CV adapté pas prêt (`TAILORED_CV_NOT_READY`) ; solde insuffisant (`INSUFFICIENT_CREDITS`) ; ton inconnu (400).

### UC-063 CV depuis une offre, sans CV global

En tant que candidat sans CV, je veux répondre seulement aux questions utiles au poste, pour avoir mon CV adapté sans tout remplir.

| Règle | Énoncé |
|---|---|
| R1 | Proposé sur la fiche d'une offre prête quand le candidat n'a pas de CV global. |
| R2 | Questions guidées ciblées : identité, puis les expériences, formations et compétences liées à l'offre (environ 6). Chaque question dit pourquoi elle est posée. Une question se passe : rien n'est inventé. |
| R3 | Réponse à l'écrit ou à la voix (transcription existante). Les réponses sont gardées comme un brouillon de CV global. |
| R4 | À la fin, un récapitulatif ; « Créer mon CV · 4 crédits » enregistre le CV global, puis lance le CV adapté. Les 4 crédits sont réservés à ce moment seulement. |
| R5 | Échec de l'adaptation : le CV global reste enregistré, les 4 crédits sont rendus. |

Refus : un CV global existe déjà (`GLOBAL_CV_EXISTS`, l'écran propose UC-060) ; offre pas prête ; solde insuffisant.

### UC-064 Modifier un CV adapté

| Règle | Énoncé |
|---|---|
| R1 | Même éditeur que le CV global (sections, aperçu en direct), enregistrement par bouton, gratuit. |
| R2 | Consigne à l'IA : portée tout le CV ou une section, 1 crédit, avant et après montrés, le candidat garde ou refuse. Le crédit reste débité en cas de refus. |
| R3 | Anti-invention de la consigne : mêmes règles que l'adaptation (`TailoredCvRules.KeepFacts`). Une consigne qui demande un fait nouveau est refusée par le contrôle et remboursée. |
| R4 | Modifier un CV adapté ne touche ni le CV global ni les autres CV adaptés (PRD R3). |
| R5 | Le score avant et après est recalculé à l'enregistrement. |

### UC-065 Versions

| Règle | Énoncé |
|---|---|
| R1 | Chaque enregistrement crée une version : génération, enregistrement manuel, consigne gardée, mise à jour depuis le CV global, retour arrière. |
| R2 | Les 20 dernières versions sont gardées par CV adapté ; la plus ancienne disparaît au-delà. |
| R3 | Revenir à une version en crée une nouvelle, copie de celle-ci : rien n'est perdu. |

### UC-066 Remonter au CV global

| Règle | Énoncé |
|---|---|
| R1 | Après l'enregistrement d'un CV adapté, les éléments absents du CV global (expérience, formation, compétence) sont proposés, une case chacun. |
| R2 | Rien n'est ajouté sans case cochée. Gratuit. Le CV global gagne une nouvelle version. |

### UC-067 Mettre à jour ses CV adaptés

| Règle | Énoncé |
|---|---|
| R1 | Après l'enregistrement du CV global, les CV adaptés qui n'ont pas ses ajouts ou changements sont listés, cochables. |
| R2 | La mise à jour recopie sans IA les ajouts et changements, sans réécrire le reste ; les retouches du candidat restent. Gratuit. |
| R3 | Une version est créée, le score recalculé. Aucune mise à jour automatique (PRD R4). |

### Questions ouvertes

1. Lettre : même langue que le CV adapté, sans choix séparé (proposé).
2. UC-063 : brouillon des réponses gardé 30 jours (proposé).
3. UC-063 : une compétence passée reste « absente » dans le score (proposé).
4. Versions : la lettre a aussi ses 20 versions (proposé) ou non.
5. UC-067 : un élément supprimé du CV global est-il retiré des CV adaptés ? Proposé : non, seuls les ajouts et modifications sont recopiés.

## Partie 2 : technique

Les réponses aux cinq questions ont été validées le 2026-12-23 telles que proposées.

### Tables (migration `CoverLettersAndVersions`)

| Table | Colonnes | Rôle |
|---|---|---|
| `tailored_cv_versions` | id, tailored_cv_id, user_id, document (jsonb), schema_version, reason, created_at | une ligne par contenu changé ; 20 gardées (les plus anciennes effacées avant l'ajout) |
| `cover_letters` | tailored_cv_id (PK), user_id, job_id (UNIQUE), tone, body (null tant que rien n'est écrit), updated_at, version | la lettre et sa dernière tâche d'écriture ; le statut se déduit de `ai_job_completed_steps` |
| `cover_letter_versions` | id, tailored_cv_id, user_id, body, tone, reason, created_at | 20 gardées |

Raisons : `generated`, `copied`, `edited`, `restored`, `updated` (CV) ; `generated`, `edited`, `restored` (lettre). La langue de la lettre est celle de `tailored_cv_contents`.

### Agrégats et règles

- `TailoredCv.Edit`, `Revert`, `Refresh` : changent le contenu et posent `ContentReason` ; le repository ajoute la version.
- `CoverLetter` (id = id du CV adapté) : `Request`, `Rewrite` (nouvelle tâche, texte gardé), `Fill`, `Edit`, `Revert`.
- `CoverLetterRules` : 2 crédits, 1 avec le CV ; tons ; R1 : 200 à 5 000 caractères, aucun nombre absent du CV et de l'offre.
- `TailoredCvRules.Refresh` / `NeedsRefresh` (UC-067) : identité du CV global, titre du CV adapté gardé ; postes et diplômes reconnus (entreprise et début, école et année) prennent les faits du CV global ; le reste s'ajoute ; rien n'est retiré.

### Tâches IA

- `cv.letter` (`CoverLetterExecutor`) : sans contenu, `AiJobDeferredException` tant que la génération du CV est en cours (le worker la repasse en fin de tour), sinon `TailoredCvNotReady` (échec, crédit rendu : R9).
- `cv.compose_tailor` (`CvComposeTailorExecutor`, UC-063) : compose le CV global depuis le brouillon, l'enregistre, puis adapte (logique commune `CvTailoring`).
- `cv.improve` avec `TailoredCvId` (UC-064 R2) : 1 crédit, les propositions se gardent par `PUT /document`.

### Endpoints (`/api/v1/me/tailored-cvs`)

| Méthode | Route | Cas |
|---|---|---|
| POST | `` (champ `letterTone`) | UC-062 R2, 4 crédits |
| POST | `/from-draft` | UC-063, 4 crédits, `Idempotency-Key` |
| PUT | `/{id}/document` | UC-064 |
| GET, POST | `/{id}/versions`, `/{id}/versions/{versionId}/restore` | UC-065 |
| GET, POST | `/updates` | UC-067 |
| POST, GET, PUT | `/{id}/letter` | UC-062 (2 crédits, `Idempotency-Key`), lecture, retouche |
| GET, POST | `/{id}/letter/versions`, `/{id}/letter/versions/{versionId}/restore` | UC-062 R8 |
| GET | `/{id}/letter/document.pdf`, `.docx` | UC-062 R6 (module Documents) |

Consigne IA : `POST /me/cv/improvements` avec `tailoredCvId`.

### Sécurité (revue `backend-security`, 2026-12-23)

- Corrigé : un CV adapté ne se supprime plus pendant sa génération (422 `TAILORED_CV_NOT_READY`) ; `cv.compose_tailor` vérifie le CV adapté et l'offre avant de composer. Sinon, supprimer pendant la génération rendait les 4 crédits en gardant le CV global composé.
- Corrigé : le contrôle de la lettre n'admet plus les nombres de l'expérience ou du diplôme demandés par l'offre, et refuse un nom propre absent du CV et de l'offre (`CoverLetterRules.AddsNames`).
- Corrigé : une écriture de lettre dépassée par une réécriture ne remplace plus la lettre.
- Corrigé : limiteur `cv-edit-user` (300 par heure et par compte) sur les écritures gratuites.
- Reste (durcissement) : clés étrangères composées `(user_id, tailored_cv_id)`, toutes les écritures passant déjà par `FindOfOwner`.

### Tests

- Unitaires : `CoverLetterTests` (10), `TailoredCvVersionsTests` (5).
- E2E : `TailoredCvEditsTests` (7) : CV et lettre ensemble, lettre seule et retouche, versions et retour, mise à jour, consigne IA, CV adapté sans CV global, accès d'un autre compte.
- Non couvert en E2E : l'échec du CV dans le cas CV et lettre ensemble (remboursement des 4 crédits), faute d'un assistant qui échoue sur commande.
