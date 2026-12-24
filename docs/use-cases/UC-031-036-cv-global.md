# UC-031 à UC-036 : créer et tenir son CV global

> Mode **light**, sans agents. Écrans validés par le user le 2026-12-21 (maquettes E05, E06, E07, E08), ainsi que les réponses aux 4 questions ouvertes. PRD : CVG-01 à CVG-06, EDIT-01, §5 (coûts), R1, R5, R7, R8.

> **Depuis le 2026-12-24** : UC-031 (12 questions, 3 crédits) est remplacé dans l'application par la création gratuite étape par étape (UC-038 et UC-039), et la vérification d'un import (UC-034) passe par les mêmes étapes. UC-032 et UC-033 ne sont plus sur aucun écran. Les routes restent en place.

## Partie 1 : métier

| N° | En tant que candidat, je veux… | Coût |
|---|---|---|
| UC-031 | créer mon CV global en répondant à des questions, une par écran, 9 sections, pour partir de mes propres mots | 3 crédits à la fin |
| UC-032 | recevoir une reformulation de ma réponse, que j'accepte, modifie ou refuse | compris dans UC-031 |
| UC-033 | répondre à la voix (2 min au plus) et corriger le texte obtenu avant de valider | compris dans UC-031 |
| UC-034 | importer un ancien CV (PDF, Word, photo ; 10 Mo) puis vérifier ce qui a été lu avant d'enregistrer | 3 crédits |
| UC-035 | voir mon CV global et son score sur 100 avec 3 à 5 conseils | gratuit |
| UC-036 | modifier mon CV global à la main, champ par champ, enregistré tout seul | gratuit |

### Règles

- **R1** Un seul CV global par compte. Le créer une deuxième fois (parcours ou import) est refusé : `GLOBAL_CV_EXISTS` (409).
- **R2** Le parcours guidé garde chaque réponse dès qu'elle est saisie (brouillon). On peut arrêter et reprendre, sur un autre appareil aussi.
- **R3** Une section peut être passée ; elle reste vide et pourra être remplie plus tard.
- **R4** Les 3 crédits du parcours sont **réservés au clic sur « Créer mon CV »**, débités si la création réussit, rendus si elle échoue (Q1 tranchée). Rien n'est payé si l'on abandonne.
- **R5** Les reformulations et les transcriptions vocales sont comprises dans le prix du parcours (Q2), mais limitées en nombre par compte (`ai-user`).
- **R6** Une reformulation est **proposée, jamais imposée** (CVG-04) : rien ne change sans l'accord du candidat. Elle n'ajoute aucune information (anti-invention).
- **R7** Solde insuffisant au moment de payer : `INSUFFICIENT_CREDITS` (422) ; l'écran propose de recharger et le brouillon reste intact (Q4).
- **R8** Import : PDF, Word (.docx) ou image (JPEG, PNG, WebP), 10 Mo au plus, type vérifié sur le contenu du fichier et non sur son nom. Le fichier est effacé dès la fin de la lecture.
- **R9** Un import lu ne devient le CV global qu'après vérification et « Enregistrer » (gratuit). La lecture débite 3 crédits ; un échec les rend.
- **R10** Le score (sur 100) et ses conseils se calculent à chaque lecture du CV : gratuits, sans IA, donc à jour après chaque modification (Q3).
- **R11** La modification à la main est gratuite. Deux appareils qui enregistrent en même temps : le second reçoit `CONCURRENCY_CONFLICT` (409) et relit.
- **R12** Le CV global n'est jamais modifié par un CV adapté (CVG-06 ; vrai par construction, aucun cas d'usage ne l'écrit hors d'ici).

## Partie 2 : technique

### Modules

- `Cv` (Domain, Application, Infrastructure, Api) : document de CV, CV global, brouillon, import, score.
- `Ai` (Domain, Application, Infrastructure, Api) : tâche IA générique (`AiJob`) avec réservation, débit et remboursement des crédits par les commandes de `Billing` (UC-025), et worker.

### Document de CV (`CvDocument`, `schema_version` 1)

Identité (nom, poste recherché, ville, téléphone, e-mail), résumé, expériences (poste, employeur, ville, début, fin, missions), formations (diplôme, école, ville, année), compétences, langues (langue, niveau), projets, bénévolat, centres d'intérêt. Bornes de taille dans le domaine (`CvDocument.Validate`) : un document hors bornes est refusé (`CV_DOCUMENT_INVALID`, 422). Une sortie IA passe par la même validation (R7 du PRD).

### Tables

| Table | Colonnes |
|---|---|
| `global_cvs` | id, user_id (unique, R1), content (jsonb), schema_version, updated_at, version |
| `cv_drafts` | user_id (clé), content (jsonb), step, updated_at, version |
| `cv_imports` | id (= id de la tâche), user_id, content (jsonb), schema_version, created_at |
| `ai_jobs` | id, user_id, kind, credits, idempotency_key, requested_at |
| `ai_job_inputs` | job_id (clé), user_id, content_type, content (bytea) ; ligne effacée à la fin de la tâche |
| `ai_job_completed_steps` | job_id (clé), user_id, outcome (`succeeded`, `failed`), error_code, completed_at |

Statut d'une tâche déduit : pas d'étape terminée = `pending`. Toutes les clés étrangères vers `users` en cascade.

### Routes (`/api/v1`, authentifiées)

| Route | Effet |
|---|---|
| `GET /me/cv` | CV global + score + conseils ; 404 `GLOBAL_CV_NOT_FOUND` s'il n'existe pas |
| `PUT /me/cv` | enregistre le document (`version` lue) ; rend la nouvelle version |
| `GET /me/cv/draft` | brouillon du parcours (vide s'il n'existe pas) |
| `PUT /me/cv/draft` | enregistre le brouillon et l'étape atteinte |
| `POST /me/cv/draft/complete` | `Idempotency-Key` ; réserve 3 crédits, crée la tâche `cv.compose`, 202 + id de tâche |
| `POST /me/cv/rewrites` | reformulation proposée (synchrone), limiteur `ai-user` |
| `POST /me/cv/transcriptions` | multipart `audio` (3 Mo), texte transcrit, limiteur `ai-user` |
| `POST /me/cv/imports` | multipart `file` (10 Mo), `Idempotency-Key` ; réserve 3 crédits, tâche `cv.import`, 202 |
| `GET /me/cv/imports/{id}` | document lu par l'import (404 s'il n'est pas prêt ou d'un autre compte) |
| `POST /me/cv/imports/{id}/confirm` | crée le CV global à partir du document vérifié (gratuit) |
| `GET /me/ai-jobs/{id}` | statut de la tâche : `pending`, `succeeded`, `failed` + code |

### Tâches IA

1. La commande de demande (`RequestAiJobCommand`) réserve les crédits (commande imbriquée `ReserveCreditsCommand`, même transaction), insère la tâche et son entrée, et répond 202. Même `Idempotency-Key` : même tâche.
2. `AiJobWorker` (tâche de fond) prend les tâches sans étape terminée, appelle l'exécuteur de leur genre (`IAiJobExecutor`), avec **une nouvelle tentative** en cas d'échec.
3. Succès : l'exécuteur envoie sa commande de résultat (`SaveCvImportCommand`, `CreateGlobalCvFromDraftCommand`), qui enregistre le résultat et termine la tâche (`CompleteAiJobCommand` imbriquée : étape `succeeded`, débit, entrée effacée) dans la même transaction.
4. Échec après la nouvelle tentative : `FailAiJobCommand` (étape `failed`, remboursement, entrée effacée).
5. Le front relit `GET /me/ai-jobs/{id}` toutes les 2 secondes (SignalR plus tard).

### IA

Port `ICvAssistant` (reformuler, transcrire, lire un CV depuis un texte ou une image, composer le CV depuis le brouillon). Fournisseur réel à choisir (question ouverte du PRD) : d'ici là, un assistant scripté et déterministe est branché **seulement** si `Ai:EnableScriptedAssistant` vaut `true` (Development, Test) ; ailleurs, toute action IA répond `AI_UNAVAILABLE` (503). Texte des fichiers : PdfPig (PDF), Open XML SDK (Word) ; une image part telle quelle à l'assistant.

### Sécurité (périmètre critique : upload, IA, crédits, propriété)

- Chaque lecture et écriture filtre par `user_id` ; un import ou une tâche d'un autre compte répond 404.
- Upload : taille bornée avant lecture, type par signature (magic bytes), fichier en base le temps de la tâche puis effacé ; jamais servi en retour.
- Sortie IA validée par `CvDocument.Validate` avant tout enregistrement ; le texte du candidat est passé à l'assistant comme donnée, jamais comme consigne.
- m1 (traité le 2026-12-22, Gemini) : `ChatClientCvAssistant` impose un schéma JSON à chaque réponse, la relit (`CvDocumentRules`) et applique `CvFacts` (R5) : une réécriture qui ajoute un nombre est refusée (`AI_OUTPUT_REJECTED`) ; la composition ne prend du modèle que le résumé et les missions, et garde le texte du candidat là où un nombre est ajouté ; un import lu dans un texte est refusé si une année, un e-mail ou un téléphone n'y figure pas. Le texte du candidat part dans un message à part, entre balises `<donnees>`, jamais dans les consignes (`CvAssistantPrompts`, version `cv-assistant/v1`). Les journaux gardent l'action, la version de la consigne et les jetons, jamais le contenu. Reste : un import par photo ne se vérifie pas ainsi (le candidat relit avant de confirmer).
- m2 : les limites `ai-user` comptent par instance.
- m6 : sur l'offre gratuite de Gemini, Google peut utiliser les données envoyées pour améliorer ses produits ; elle ne sert qu'au développement avec des CV de test. La production passe par une offre payante (ou un autre fournisseur) avant la bêta.
- m3 : un DOCX piégé (bombe zip, paragraphe géant) et le coût CPU d'un PDF malveillant restent à borner davantage (pages limitées à 10, texte à 50 000 caractères).
- m4 : sans fournisseur IA, un import réserve puis rembourse ; il pourrait être refusé avant la réservation.
- m5 : rejouer `CompleteCvDraft` après succès répond 409 `GLOBAL_CV_EXISTS` au lieu de rendre la même tâche.
- Deux exécutions concurrentes d'une même tâche : la seconde fin est sans effet ou un conflit, jamais un double débit.
