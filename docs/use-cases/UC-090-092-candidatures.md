# UC-090 à UC-092 Postuler et suivre ses candidatures

Partie métier rédigée le 2026-12-24 d'après TRACK-01 et MSG-01 (PRD) ; maquettes « CV IA : trouver et postuler » (Choix du CV, Envoi, Envoyée, Suivi) validées par le user le même jour, avec la demande de les intégrer aux écrans existants. Mode light.

| N° | Cas d'usage | PRD | Crédits |
|---|---|---|---|
| UC-090 | Postuler à une offre, avec le CV adapté ou le CV global | TRACK-01, MSG-01 | 0 |
| UC-091 | Suivre ses candidatures : à envoyer, envoyées, entretien, refusée, acceptée, notes | TRACK-01 | 0 |
| UC-092 | Relancer une candidature restée sans réponse | TRACK-01 | 0 |

## Partie 1 : métier

### UC-090 Postuler

En tant que candidat, je veux envoyer mon CV à l'employeur depuis l'offre, pour postuler sans quitter l'application.

| Règle | Énoncé | Exemple |
|---|---|---|
| R1 | On postule à une offre **lue** (fiche prête), avec un CV adapté **prêt** de cette offre, ou avec le CV global. | |
| R2 | Une candidature par offre et par compte. | Postuler deux fois à la même offre : refus, l'écran ouvre la candidature. |
| R3 | Trois manières : **E-mail** (envoyé par notre serveur, CV en PDF joint, lettre jointe si le candidat le veut et qu'elle est écrite), **WhatsApp** et **Leur site** (ouverts sur le téléphone ; le candidat confirme ensuite « C'est envoyé »). | |
| R4 | Le message est proposé à partir des faits du CV et de l'offre, **sans IA**, dans la langue de l'offre, gratuit et modifiable. Un fait absent n'est pas inventé : sa phrase disparaît. | CV sans expérience : pas de phrase « Je travaille comme ». |
| R5 | Rien ne part sans l'accord du candidat : un seul destinataire, qu'il voit et peut corriger. L'adresse proposée est celle écrite dans l'offre, sinon le champ est vide. | |
| R6 | Un e-mail demande une adresse **vérifiée** sur le compte : la réponse de l'employeur y arrive (`Reply-To`). | Sans adresse vérifiée : refus, l'écran mène au profil. |
| R7 | 10 e-mails (candidatures et relances) sur 24 heures par compte. Supprimer une candidature ne remet pas ce compteur à zéro. | Le 11e est refusé jusqu'au lendemain. |
| R8 | L'e-mail n'a pas pu partir : la candidature n'est pas gardée comme envoyée, le candidat peut réessayer. | |
| R9 | L'e-mail dit qui l'envoie : nom du candidat « via CV IA », et une ligne de bas de message. | |

### UC-091 Suivre

| Règle | Énoncé |
|---|---|
| R1 | « À envoyer » n'est pas saisi : ce sont les CV adaptés prêts dont l'offre n'a pas encore de candidature (le plus récent par offre). |
| R2 | Étapes notées par le candidat : entretien (avec date et heure), refusée, acceptée, ou de nouveau en attente (pour corriger une erreur). La dernière étape notée fait foi, l'historique reste. |
| R3 | Date limite de l'offre affichée ; signalée à partir de 2 jours avant pour une candidature à envoyer. |
| R4 | Une note libre par candidature, 2 000 caractères. |
| R5 | Supprimer une candidature efface le message, le destinataire, les étapes et la note. L'e-mail déjà parti reste chez l'employeur, l'écran le dit. |

### UC-092 Relancer

| Règle | Énoncé |
|---|---|
| R1 | Relance proposée 7 jours après le dernier envoi, sans réponse notée. |
| R2 | Le message de relance est proposé et modifiable ; le CV est de nouveau joint. |
| R3 | 24 heures au moins entre deux envois, 3 relances au plus, aucune après une réponse (refusée ou acceptée). |

Refus : offre, CV ou candidature absents ou d'un autre compte (404) ; `JOB_OFFER_NOT_READY` ; `TAILORED_CV_NOT_READY` ; `APPLICATION_ALREADY_EXISTS` (409) ; `APPLICATION_EMAIL_NOT_VERIFIED` ; `APPLICATION_RECIPIENT_INVALID` ; `APPLICATION_MESSAGE_INVALID` ; `APPLICATION_DAILY_LIMIT` ; `FOLLOW_UP_TOO_SOON` ; `FOLLOW_UP_LIMIT` ; `APPLICATION_CLOSED` ; `APPLICATION_STEP_INVALID` ; `APPLICATION_NOT_SENT` (503, refus certain du serveur d'envoi : rien n'est parti, la limite n'est pas entamée) ; `APPLICATION_SEND_UNCERTAIN` (503, coupure pendant l'envoi : l'e-mail a pu partir, l'essai compte dans la limite).

Hors périmètre : rappels par notification ou e-mail (avec ALERT-01), « CV ouvert » (avec le lien public), message écrit par l'IA (1 crédit), entraînement à l'entretien.

## Partie 2 : technique

Module `JobApplications` (dépend de JobOffers, Cv, Documents et Identity par leurs queries). Agrégat `JobApplication`, une par (compte, offre) ; ids de la candidature, de l'envoi et de l'étape générés par le front.

| Table | Colonnes |
|---|---|
| `job_applications` | `id`, `user_id`, `offer_id` (unique avec `user_id`), `tailored_cv_id` (vide = CV global), `note`, `created_at`, `version` |
| `job_application_sends` | `id`, `application_id` (vide après suppression : compteur R7), `user_id`, `channel`, `recipient`, `sent_at` |
| `job_application_messages` | `send_id`, `user_id`, `subject`, `body` |
| `job_application_steps` | `id`, `application_id`, `user_id`, `step`, `occurs_at`, `recorded_at` |

Envoi en étapes (`ICommandInSteps`) : pièces jointes préparées, envoi **enregistré** et validé, e-mail remis au serveur SMTP, puis envoi **retiré** si le serveur refuse. En cas de doute (coupure, délai de 25 s), l'envoi est retiré de la candidature mais reste compté. Couper la requête n'arrête pas une remise commencée. Les envois d'un compte se comptent sous un verrou (`pg_advisory_xact_lock`) : des envois simultanés ne passent pas la limite. Un double clic ne peut donc pas écrire deux fois à l'employeur : le même `sendId` rend la même réponse.

| Route | Rôle |
|---|---|
| `GET /me/job-offers/{offerId}/application-draft?tailoredCvId=` | message et destinataire proposés |
| `POST /me/applications` | postuler (201) |
| `GET /me/applications`, `GET /me/applications/{id}` | liste (à envoyer, envoyées) et détail |
| `GET /me/applications/{id}/follow-up-draft`, `POST /me/applications/{id}/follow-ups` | relancer |
| `POST /me/applications/{id}/steps`, `PUT /me/applications/{id}/note`, `DELETE /me/applications/{id}` | suivre |

Fiche d'offre : un `contact` facultatif (e-mail, téléphone, adresse web), gardé seulement s'il est écrit dans l'annonce ; une correction de la fiche ne l'efface pas.

## Front

Module `modules/candidate/applications`.

- **Navigation** : « Candidatures » dans la barre latérale ; onglet « Suivi » sur mobile (nom court, `tabTitleId`), à la place de « Crédits ». Le solde reste dans l'en-tête de l'accueil, le profil et la barre latérale.
- **Entrées** : page d'offre, CV adapté, tuile de l'accueil. Une offre sans CV adapté montre la carte « Postuler à cette offre » ; dès qu'un CV existe, « Postuler » devient le bouton principal et un autre CV se demande dans la carte.
- **Écrans** : liste (nombre du mois, entretien à venir, à envoyer, envoyées), choix du CV, message (e-mail, WhatsApp, leur site), confirmation, détail (étape, entretien, note, ce qui a été envoyé, suppression), relance.
- **Lectures et écritures** : `applicationsApi` (tag `Applications`), thunks `sendApplication`, `sendFollowUp`, `recordApplicationStep`, `writeApplicationNote`, `deleteApplication`.
- Une demande d'envoi garde son `sendId` tant que la réponse n'est pas connue ; un nouvel essai après un refus certain en prend un autre (`needsNewSend`).

## Audit sécurité (2026-12-24)

Corrigés : envoi incertain (C1), envois simultanés (I1), nom et bas de message (une partie de I2), course à la suppression (une partie de I4), commentaires HTML des annonces (M1), contact partiel (M2), effacement des contacts échus (M3), TLS obligatoire hors développement (M4), caractères invisibles (M5). Restent ouverts : voir `docs/backlog.md`.
