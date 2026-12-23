# UC-050 à UC-061 Offres d'emploi et CV adaptés (étape 1)

Partie métier et maquettes validées par le user le 2026-12-22. Mode light, sans agents. PRD : OFF-01 à OFF-05, CVA-01, CVA-03, CVA-05, EXP-02, E09 à E12, E15, §5, R2 à R8, R12, §8 (pipeline d'un CV adapté).

## Découpage

| N° | Cas d'usage | PRD | Écran | Crédits |
|---|---|---|---|---|
| UC-050 | Coller le texte d'une offre | OFF-03 | E09 | 0 |
| UC-051 | Envoyer une capture ou une photo de l'offre | OFF-02 | E09 | 0 |
| UC-052 | Coller le lien d'une offre | OFF-01, R12 | E09 | 0 |
| UC-053 | Vérifier et corriger la fiche de l'offre | OFF-04 | E10 | 0 |
| UC-054 | Voir son score de correspondance avant de payer | OFF-05 | E10 | 0 |
| UC-060 | Générer un CV adapté à une offre, avec le score avant et après | CVA-01, CVA-03 | E11, E12 | 3 |
| UC-061 | Voir et gérer ses CV adaptés (renommer, dupliquer, supprimer) | CVA-05 | E15 | 0 |

Étapes suivantes (fiches à écrire après celle-ci) : UC-062 lettre de motivation (CVA-04, 2 crédits, 4 avec le CV), UC-063 CV depuis une offre sans CV global (CVA-02, 4 crédits), UC-064 modifier un CV adapté à la main et par l'IA (EDIT-01, EDIT-02), UC-065 versions et retour arrière (EDIT-03), UC-066 remonter une info au CV global (EDIT-04), UC-067 mettre à jour ses CV adaptés depuis le CV global (EDIT-05).

## Partie 1 : métier

### UC-050 à UC-052 Ajouter une offre

**En tant que** candidat, **je veux** donner une offre par son texte, une capture ou son lien **pour** que l'application la lise à ma place.

| # | Règle | Exemple |
|---|---|---|
| R1 | Trois manières, en onglets sur E09 : Lien, Capture, Texte. L'onglet ouvert par défaut est Lien. | |
| R2 | Texte : 15 000 caractères au plus, 100 au moins. | Une annonce copiée depuis WhatsApp. |
| R3 | Capture : JPG, PNG ou WEBP, 10 Mo au plus, une seule image ; lue par l'IA vision. | Affiche Facebook. |
| R4 | Lien : page publique en http ou https ; lecture en moins de 15 s ; les PDF liés sont lus. Échec : « On n'a pas pu lire cette page. Envoie une capture ou colle le texte », avec les deux boutons. On ne contourne aucune protection (LinkedIn). | |
| R5 | Un lien déjà lu (même adresse, normalisée) réutilise la lecture existante, pour tous les candidats (R12) : instantané. | Deux candidats collent la même offre de l'ONG. |
| R6 | Lire une offre est gratuit, mais limité (anti-abus) : 20 offres par jour et par compte. | 21e offre du jour : « Reviens demain ». |
| R7 | La lecture se fait en tâche de fond avec la progression (lecture, extraction) ; le candidat peut quitter et revenir. | |
| R8 | Ce qui n'est pas une offre d'emploi (menu de restaurant, page vide) est refusé : `NOT_A_JOB_OFFER`, « Ce texte ne ressemble pas à une offre ». | |
| R9 | Les fichiers et le texte brut d'une offre sont effacés après 90 jours ; la fiche extraite et les CV adaptés restent. | |

### UC-053 Vérifier la fiche de l'offre

| # | Règle |
|---|---|
| R1 | La fiche montre : poste, entreprise, lieu, type de contrat, missions, compétences demandées, diplôme, expérience, langue, date limite. Un champ non trouvé reste vide, jamais inventé. |
| R2 | Chaque champ se corrige, gratuitement. La correction ne vaut que pour le candidat (la lecture partagée du lien n'est pas modifiée). |
| R3 | Date limite passée : bandeau discret « La date limite est passée », sans blocage. |
| R4 | Langue de l'offre détectée (FR ou EN) : c'est la langue du futur CV adapté par défaut. |

### UC-054 Score de correspondance

| # | Règle | Exemple |
|---|---|---|
| R1 | Gratuit, calculé dès que la fiche est prête : score sur 100, compétences présentes (dans le CV global) et manquantes. | 62/100 ; présentes : Excel, comptabilité ; manquantes : SAP. |
| R2 | Recalculé après une correction de la fiche ou un changement du CV global. | |
| R3 | Sans CV global : pas de score, l'écran propose de créer le CV global (UC-063 viendra plus tard). | |
| R4 | Pour une compétence manquante, l'IA dit comment valoriser l'existant, sans l'inventer (R6 du PRD). | « Tu n'as pas SAP, mais tu as utilisé Sage : mets-le en avant. » |

### UC-060 Générer un CV adapté

**En tant que** candidat, **je veux** un CV adapté à une offre **pour** avoir plus de réponses.

| # | Règle | Exemple |
|---|---|---|
| R1 | Coût : 3 crédits, affichés sur le bouton « Générer mon CV · 3 crédits ». Réservés, débités au succès, rendus en cas d'échec (R8). | |
| R2 | Le CV adapté est une copie complète et indépendante du CV global, liée à l'offre et à la version du CV global d'origine (R2). Le CV global ne change jamais (CVG-06, R3). | |
| R3 | L'IA sélectionne, réordonne et reformule selon l'offre, sans rien inventer (R5) : chaque employeur, diplôme, date et compétence du CV adapté existe dans le CV global. Contrôle automatique ; une sortie qui ajoute est refusée, nouvelle tentative, puis remboursement. | |
| R4 | Langue du CV = langue de l'offre par défaut (CVA-01) ; avant de générer, le candidat peut garder la langue de son CV global. | Offre en anglais, CV global en français : CV adapté en anglais, sauf choix contraire. |
| R5 | Durée : moins de 30 s ; écran E11 avec les étapes (lecture, sélection, rédaction) ; annulable avant la fin (crédits rendus). | |
| R6 | Le résultat (E12) montre l'aperçu, le score avant et après, et les écarts restants (CVA-03). | 62 → 84 ; reste : SAP. |
| R7 | Mise en page, style (UC-048) et format du CV global sont repris ; ils se changent ensuite gratuitement pour ce CV. | |
| R8 | Le PDF et le Word d'un CV adapté payé se téléchargent sans limite et gratuitement (EXP-02). | |
| R9 | Titre par défaut : « Poste · Entreprise ». | « Comptable · Sotrac » |
| R10 | Générer deux fois pour la même offre est permis (deuxième paiement), avec un avertissement « Tu as déjà un CV pour cette offre ». | |

### UC-061 Gérer ses CV adaptés

| # | Règle |
|---|---|
| R1 | Mes CV (E15) : une carte par CV adapté, avec le titre, l'entreprise, le score après, la date ; les plus récents en haut. |
| R2 | Renommer (60 caractères), dupliquer (gratuit, copie indépendante), supprimer (confirmation, définitif, pas de remboursement). |
| R3 | Vide : illustration et « Adapter mon CV à une offre ». Sans CV global : « Crée d'abord ton CV global ». |

### Refus communs

| Cas | Code |
|---|---|
| Offre d'un autre compte | `JOB_OFFER_NOT_FOUND` (404, jamais 403) |
| Lien non lisible | `JOB_OFFER_LINK_UNREADABLE` |
| Adresse interdite (réseau privé, autre protocole) | `JOB_OFFER_LINK_INVALID` |
| Pas une offre | `NOT_A_JOB_OFFER` |
| Trop d'offres aujourd'hui | `JOB_OFFER_DAILY_LIMIT` |
| Pas de CV global | `GLOBAL_CV_NOT_FOUND` |
| Solde insuffisant | `INSUFFICIENT_CREDITS` |

### Questions ouvertes

| # | Question | Proposition |
|---|---|---|
| Q1 | Limite de 20 offres par jour et par compte ? | Oui |
| Q2 | Un CV adapté dans une autre langue que le CV global, c'est une traduction (V2 dans le PRD) au prix normal de 3 crédits ? | Oui, au prix normal : c'est la règle CVA-01 |
| Q3 | Générer deux fois pour la même offre se paie deux fois ? | Oui, avec l'avertissement |
| Q4 | Annuler une génération en cours rend les crédits ? | Oui |
| Q5 | Le style et le modèle d'un CV adapté se règlent à part du CV global ? | Oui, copiés à la création puis indépendants |

## Partie 2 : technique

Décisions du 2026-12-23 (mode light, sans agents) : les propositions des questions Q1 à Q5 sont retenues.

### Module `JobOffers` (UC-050 à UC-054)

**Agrégat `JobOffer`** (racine, `Domain/JobOffers`) : id venu du front (UUID v7), `UserId`, `Source` (`text`, `image`, `link`), `JobId` (la tâche de lecture), `CreatedAt`, et la fiche `JobOfferSheet?` (vide tant que la lecture n'a pas réussi). Statut **déduit**, jamais stocké : fiche présente = `ready` ; tâche échouée = `failed` (avec son code) ; sinon `reading`.

**`JobOfferSheet`** (value object, jsonb) : `Title`, `Company`, `Location`, `ContractType` (`cdi`, `cdd`, `internship`, `freelance`, `temporary`, `other`, ou vide), `Missions` (20 au plus), `Skills` (30 au plus), `Education`, `Experience`, `Language` (`fr` ou `en`), `Deadline` (date ou vide). `JobOfferSheetRules.Validate` borne chaque champ (texte court 120, texte long 600) ; une sortie IA hors bornes est refusée (R7).

| Table | Colonnes | Note |
|---|---|---|
| `job_offers` | id, user_id, source, job_id, created_at, version | index (user_id, created_at) pour la limite du jour |
| `job_offer_sheets` | offer_id, user_id, sheet (jsonb), language, updated_at | 1-1 avec `job_offers`, même agrégat |
| `job_offer_link_readings` (UC-052) | id, url_hash, url, sheet (jsonb), language, read_at | lecture partagée d'un lien (R12) : **sans `user_id`**, exception notée dans `docs/domains.md` ; `url_hash` unique |

**Tâche IA gratuite** : lire une offre coûte 0 crédit. `AiJob` accepte une tâche sans réservation (`ReservationId` vide) : `RequestAiJob` ne réserve rien pour 0 crédit, `CompleteAiJob` et `FailAiJob` ne débitent ni ne remboursent rien. Migration : `ai_jobs.reservation_id` devient nullable. Genre `offer.read`.

**Texte brut** : il n'est gardé que dans l'entrée de la tâche, effacée à la fin de la lecture (plus strict que R9 : rien à purger à 90 jours).

**Port** `IJobOfferReader.Read(JobOfferSource)` (texte ou image) → `JobOfferSheet`, ou `NotAJobOffer` (`NOT_A_JOB_OFFER`, refus métier : pas de nouvelle tentative). Adapters : Gemini (`ChatClientJobOfferReader`, sortie JSON par schéma, texte de l'offre entre balises `<donnees>`, donnée non fiable), scripté (Development, Test), indisponible (`AI_UNAVAILABLE`). Prompt versionné `job-offer-reader/v1`.

| Cas | Route | Réponse | Erreurs |
|---|---|---|---|
| UC-050, UC-051 | `POST /me/job-offers` (`{ id, text }`) ; `POST /me/job-offers/images` (multipart : `image`, `id`) | 202 `{ offerId, jobId }` | 400, 409 (id pris), 422 `JOB_OFFER_DAILY_LIMIT`, `JOB_OFFER_TEXT_TOO_SHORT`, `JOB_OFFER_TEXT_TOO_LONG` |
| UC-052 | `POST /me/job-offers/links` (`{ id, url }`) | 202, ou 201 `{ offerId, jobId: null }` si le lien a été lu il y a moins de 30 jours (R5) | 422 `JOB_OFFER_LINK_INVALID`, `JOB_OFFER_DAILY_LIMIT` ; la tâche échoue en `JOB_OFFER_LINK_UNREADABLE` |
| lecture | `GET /me/job-offers/{id}` | `{ id, source, status, errorCode, sheet, version, createdAt }` | 404 `JOB_OFFER_NOT_FOUND` |
| UC-053 | `PUT /me/job-offers/{id}/sheet` | 200 fiche corrigée | 404, 409 (version), 422 `JOB_OFFER_NOT_READY`, `JOB_OFFER_SHEET_INVALID` |
| UC-054 | `GET /me/job-offers/{id}/match` | `{ score, present[], missing[] }` | 404 `JOB_OFFER_NOT_FOUND`, 404 `GLOBAL_CV_NOT_FOUND` (sans CV global, comme `GET /me/cv`) |

**Limite du jour** (Q1) : 20 offres sur les dernières 24 h glissantes, comptées sur `job_offers` (règle métier, 422), plus le limiteur `job-offer-user` (30 par heure et par compte ; le limiteur `ai-job-user`, 10 par heure, aurait bloqué la saisie d'offres gratuites).

**Score de correspondance (UC-054)** : calcul **déterministe et gratuit**, sans IA, à chaque lecture : compétences de la fiche comparées aux compétences, missions, résumé et diplômes du CV global (mots normalisés : casse, accents, pluriels simples). Score = 80 × part des compétences présentes + 20 × part des mots du titre retrouvés (le titre seul compte si l'offre ne liste aucune compétence). Les conseils de R4 (valoriser l'existant) sont rédigés par l'IA au moment de la génération du CV adapté (UC-060, écarts restants), pour rester gratuits avant paiement.

**Lien (UC-052, périmètre critique SSRF)** : `IJobOfferPageFetcher` dans l'infrastructure. `http` ou `https` seulement, ports 80 et 443, résolution DNS dans le `ConnectCallback` du `SocketsHttpHandler` puis refus de toute adresse privée, de bouclage, locale ou réservée (IPv4 et IPv6), à chaque redirection (5 au plus) ; 15 s au total ; 2 Mo au plus ; `text/html`, `application/xhtml+xml`, `text/plain` ou `application/pdf` (PdfPig) ; texte gardé de 100 à 15 000 caractères ; aucun cookie ni en-tête d'authentification ; aucune protection contournée. Adresse normalisée (schéma et hôte en minuscules, sans fragment ni paramètres de suivi `utm_*`) puis hachée (SHA-256) pour le cache partagé.

**Lecture partagée (UC-052 R5)** : une lecture réussie d'un lien est rangée dans `job_offer_link_readings` par `SaveJobOfferSheet` ; un autre candidat qui donne le même lien dans les 30 jours reçoit une offre prête tout de suite (`job_id` vide, aucune tâche). Après 30 jours, le lien est relu et la lecture remplacée. Une correction (UC-053) ne touche que la fiche du candidat. `job_offers.job_id` devient nullable (migration `JobOfferLinks`).

**Audit de sécurité UC-052 (2026-12-23, mode light, fait par la session)** :

| Point | Constat | Traitement |
|---|---|---|
| SSRF par adresse privée, métadonnées du cloud, IPv6, IPv4 mappée | bloqué : `PublicAddresses.IsPublic` sur chaque adresse résolue, toutes doivent être publiques | testé (18 adresses refusées, 3 acceptées) |
| Rebinding DNS | bloqué : la connexion se fait sur les adresses déjà vérifiées, résolues dans le `ConnectCallback` | par construction |
| Redirection vers une adresse interne | bloqué : redirections manuelles, chacune normalisée puis connectée par le même `ConnectCallback` | 5 au plus |
| Port interne d'un hôte public (6379, 22) | bloqué : ports 80 et 443 seulement | testé |
| Schéma `file:`, `ftp:`, `javascript:`, identifiants dans l'URL | refusés à la normalisation (`JOB_OFFER_LINK_INVALID`) | testé (E2E et unit) |
| Bombe de décompression, page énorme | lecture coupée à 2 Mo décompressés, 15 s au total | par construction |
| PDF piégé | toute erreur de PdfPig donne `JOB_OFFER_LINK_UNREADABLE` | par construction |
| Injection de prompt par la page | le texte de la page passe par le même lecteur que le texte collé (données entre balises, sortie par schéma, R7) | comme UC-050 |
| Empoisonnement du cache partagé | aucun cookie ni proxy : seule la page publique est lue ; une correction reste propre au candidat | accepté |
| Propriété | offres filtrées par `user_id` ; la lecture partagée ne contient que la fiche d'une page publique | testé (404 sur l'offre d'un autre) |

Aucun constat critique restant.

### Module `Cv`, CV adaptés (UC-060, UC-061)

**Agrégat `TailoredCv`** (`Domain/Cv`) : id venu du front, `UserId`, `OfferId`, `JobId` (vide pour une copie), `Title` (60 caractères, R9 « Poste · Entreprise »), `CreatedAt`, et `TailoredCvContent?` (document, langue, score avant, score après). Statut déduit : contenu présent = `ready` ; tâche échouée = `failed` ; sinon `generating`.

| Table | Colonnes | Note |
|---|---|---|
| `tailored_cvs` | id, user_id, offer_id, job_id, title, created_at, version | index (user_id, created_at) pour Mes CV ; `job_id` unique |
| `tailored_cv_contents` | tailored_cv_id, user_id, document (jsonb), schema_version, language, score_before, score_after | 1-1, même agrégat |

**Anti-invention (R3)** : `TailoredCvRules.KeepFacts(global, proposition)`. Identité, postes (repérés par entreprise et date de début), diplômes (école et année) sont repris du CV global ; seuls le titre visé, le résumé, les intitulés, les missions et l'ordre viennent de l'IA. Un poste ou un diplôme absent du CV global refuse la sortie (`AI_OUTPUT_REJECTED` : nouvelle tentative, puis remboursement) ; une compétence absente est retirée ; un texte qui ajoute un nombre est remplacé par le texte d'origine.

**Score (CVA-03)** : `JobOfferMatch` sur la fiche du moment, avant (CV global) et après (CV adapté), gardés avec le contenu ; les compétences encore absentes se recalculent à la lecture.

| Cas | Route | Réponse | Erreurs |
|---|---|---|---|
| UC-060 | `POST /me/tailored-cvs` (`{ id, offerId, language }`, `Idempotency-Key`) | 202 `{ tailoredCvId, jobId, credits }` | 404 `JOB_OFFER_NOT_FOUND`, `GLOBAL_CV_NOT_FOUND` ; 422 `JOB_OFFER_NOT_READY`, `INSUFFICIENT_CREDITS` |
| lecture | `GET /me/tailored-cvs/{id}` | `{ id, offerId, title, status, errorCode, document, language, scoreBefore, scoreAfter, missing[], version, createdAt }` | 404 `TAILORED_CV_NOT_FOUND` |
| UC-061 | `GET /me/tailored-cvs` | cartes `{ id, offerId, title, status, scoreAfter, createdAt }`, 100 au plus | |
| UC-061 | `PUT /me/tailored-cvs/{id}/title` (`{ version, title }`) | 200 `{ tailoredCvId, version, title }` | 404, 409, 422 `TAILORED_CV_TITLE_INVALID` |
| UC-061 | `POST /me/tailored-cvs/{id}/copies` (`{ id }`) | 201 | 404, 409, 422 `TAILORED_CV_NOT_READY` |
| UC-061 | `DELETE /me/tailored-cvs/{id}` | 204 | 404 |
| R8 | `GET /me/tailored-cvs/{id}/preview`, `/document.pdf`, `/document.docx` | fichier, mêmes paramètres que le CV global | 404, 422 |

**Audit de sécurité UC-060 et UC-061 (2026-12-23, mode light, fait par la session)** :

| Point | Constat | Traitement |
|---|---|---|
| Propriété (IDOR) | chaque lecture, écriture, copie et téléchargement filtre par `user_id` ; l'offre se lit par la query du compte | testé (404 pour un autre compte sur lecture, suppression, PDF, copie) |
| Double débit | le même id rend la même génération ; la même clé `Idempotency-Key` rend la même tâche, et un autre id sur cette tâche bute sur `ux_tailored_cvs_job` (409) | testé (un seul débit de 3) |
| Suppression pendant la génération | l'enregistrement échoue en `TAILORED_CV_NOT_FOUND`, la tâche échoue et les crédits sont rendus | par construction |
| Injection de prompt par l'offre | l'offre est une donnée entre balises `<offre>` ; sortie par schéma, puis `KeepFacts` : identité, postes, dates et diplômes viennent toujours du CV global | testé (unitaire) |
| Solde | réservé dans la même transaction que la demande ; refus `INSUFFICIENT_CREDITS` | testé |

Aucun constat critique restant.

**Écarts assumés pour le MVP** (notés au backlog) : la mise en page et le style restent ceux du CV global (Q5 reportée) ; l'annulation d'une génération en cours (R5, Q4) n'est pas encore offerte ; les conseils de R4 (UC-054) ne sont pas encore rédigés par l'IA.
