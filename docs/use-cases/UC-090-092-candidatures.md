# UC-090 à UC-092 Postuler et suivre ses candidatures

Partie métier rédigée le 2026-12-24 d'après TRACK-01 et MSG-01 (PRD) ; maquettes « CV IA : trouver et postuler » (Choix du CV, Envoi, Envoyée, Suivi) validées par le user le même jour, avec la demande de les intégrer aux écrans existants. Mode light.

**Changement du 2026-12-25, demandé par le user** : le candidat envoie lui-même depuis sa messagerie ou WhatsApp, tout est prérempli ; l'API n'envoie plus d'e-mail et « Leur site » disparaît. R3, R6, R7, R8 et R9 ont changé.

| N° | Cas d'usage | PRD | Crédits |
|---|---|---|---|
| UC-090 | Postuler à une offre, avec le CV adapté ou le CV global | TRACK-01, MSG-01 | 0 |
| UC-091 | Suivre ses candidatures : à envoyer, envoyées, entretien, refusée, acceptée, notes | TRACK-01 | 0 |
| UC-092 | Relancer une candidature restée sans réponse | TRACK-01 | 0 |

## Partie 1 : métier

### UC-090 Postuler

En tant que candidat, je veux que mon e-mail ou mon message WhatsApp à l'employeur soit déjà écrit, pour n'avoir plus qu'à l'envoyer.

| Règle | Énoncé | Exemple |
|---|---|---|
| R1 | On postule à une offre **lue** (fiche prête), avec un CV adapté **prêt** de cette offre, ou avec le CV global. | |
| R2 | Une candidature par offre et par compte. | Postuler deux fois à la même offre : refus, l'écran ouvre la candidature. |
| R3 | Deux manières : **E-mail** et **WhatsApp**. L'application du candidat s'ouvre avec le destinataire, l'objet et le message déjà écrits ; le CV en PDF (et la lettre, si elle est écrite et qu'il la veut) se télécharge au même moment, à joindre lui-même. Il envoie, puis touche « C'est envoyé » : la candidature entre dans le suivi. | Un ordinateur sans messagerie : un lien ouvre le même message dans Gmail. |
| R4 | Le message est proposé à partir des faits du CV et de l'offre, **sans IA**, dans la langue de l'offre, gratuit et modifiable. Un fait absent n'est pas inventé : sa phrase disparaît. | CV sans expérience : pas de phrase « Je travaille comme ». |
| R5 | Rien ne part sans l'accord du candidat : un seul destinataire, qu'il voit et peut corriger. L'adresse proposée est celle écrite dans l'offre, sinon le champ est vide. | |
| R6 | Aucune adresse vérifiée n'est demandée : l'e-mail part de la messagerie du candidat, la réponse y arrive. | |
| R7 | Rien ne part de nos serveurs : il n'y a plus de limite d'e-mails par jour (reste le limiteur de débit de la route). | |
| R8 | « C'est envoyé » se note une seule fois, même touché deux fois ou renvoyé après une coupure. | |
| R9 | Les anciens envois notés « Leur site » restent lisibles dans le suivi ; aucun nouveau. | |

### UC-091 Suivre

| Règle | Énoncé |
|---|---|
| R1 | « À envoyer » n'est pas saisi : ce sont les CV adaptés prêts dont l'offre n'a pas encore de candidature (le plus récent par offre). |
| R2 | Étapes notées par le candidat : entretien (avec date et heure), refusée, acceptée, ou de nouveau en attente (pour corriger une erreur). La dernière étape notée fait foi, l'historique reste. |
| R3 | Date limite de l'offre affichée ; signalée à partir de 2 jours avant pour une candidature à envoyer. |
| R4 | Une note libre par candidature, 2 000 caractères. |
| R5 | Supprimer une candidature efface ses envois, leurs messages et destinataires, les étapes et la note. L'e-mail déjà parti reste chez l'employeur, l'écran le dit. |

### UC-092 Relancer

| Règle | Énoncé |
|---|---|
| R1 | Relance proposée 7 jours après le dernier envoi, sans réponse notée. |
| R2 | Le message de relance est proposé et modifiable ; le CV se télécharge de nouveau. Un CV adapté supprimé depuis est remplacé par le CV global. |
| R3 | 24 heures au moins entre deux envois, 3 relances au plus, aucune après une réponse (refusée ou acceptée). |

Refus : offre, CV ou candidature absents ou d'un autre compte (404) ; `JOB_OFFER_NOT_READY` ; `TAILORED_CV_NOT_READY` ; `APPLICATION_ALREADY_EXISTS` (409) ; `APPLICATION_RECIPIENT_INVALID` ; `APPLICATION_MESSAGE_INVALID` ; `FOLLOW_UP_TOO_SOON` ; `FOLLOW_UP_LIMIT` ; `APPLICATION_CLOSED` ; `APPLICATION_STEP_INVALID`.

Hors périmètre : rappels par notification ou e-mail (avec ALERT-01), « CV ouvert » (avec le lien public), message écrit par l'IA (1 crédit), entraînement à l'entretien.

## Partie 2 : technique

Module `JobApplications` (dépend de JobOffers, Cv, Documents et Identity par leurs queries). Agrégat `JobApplication`, une par (compte, offre) ; ids de la candidature, de l'envoi et de l'étape générés par le front.

| Table | Colonnes |
|---|---|
| `job_applications` | `id`, `user_id`, `offer_id` (unique avec `user_id`), `tailored_cv_id` (vide = CV global), `note`, `created_at`, `version` |
| `job_application_sends` | `id`, `application_id` (vide si l'offre a été supprimée : la ligne est alors effacée par `ExpiredContactsPurger`), `user_id`, `channel` (`email`, `whatsapp`, et `site` pour les anciens), `recipient`, `sent_at` |
| `job_application_messages` | `send_id`, `user_id`, `subject`, `body` |
| `job_application_steps` | `id`, `application_id`, `user_id`, `step`, `occurs_at`, `recorded_at` |

`SendApplication` et `SendFollowUp` **notent** l'envoi, chacun dans une seule transaction : l'offre et le CV du compte sont vérifiés, puis la candidature est enregistrée. Le même `sendId` rend la même réponse.

| Route | Rôle |
|---|---|
| `GET /me/job-offers/{offerId}/application-draft?tailoredCvId=` | message et destinataire proposés |
| `POST /me/applications` | noter une candidature envoyée (201) |
| `GET /me/applications`, `GET /me/applications/{id}` | liste (à envoyer, envoyées) et détail |
| `GET /me/applications/{id}/follow-up-draft`, `POST /me/applications/{id}/follow-ups` | proposer une relance, puis noter celle qui est envoyée |
| `POST /me/applications/{id}/steps`, `PUT /me/applications/{id}/note`, `DELETE /me/applications/{id}` | suivre |

Fiche d'offre : un `contact` facultatif (e-mail, téléphone, adresse web), gardé seulement s'il est écrit dans l'annonce ; une correction de la fiche ne l'efface pas.

## Front

Module `modules/candidate/applications`.

- **Navigation** : « Candidatures » dans la barre latérale ; onglet « Suivi » sur mobile (nom court, `tabTitleId`), à la place de « Crédits ». Le solde reste dans l'en-tête de l'accueil, le profil et la barre latérale.
- **Entrées** : page d'offre, CV adapté, tuile de l'accueil. Une offre sans CV adapté montre la carte « Postuler à cette offre » ; dès qu'un CV existe, « Postuler » devient le bouton principal et un autre CV se demande dans la carte.
- **Écrans** : liste (nombre du mois, entretien à venir, à envoyer, envoyées), choix du CV, message (e-mail, WhatsApp), confirmation, détail (étape, entretien, note, ce qui a été envoyé, suppression), relance.
- **Lectures et écritures** : `applicationsApi` (tag `Applications`), thunks `sendApplication`, `sendFollowUp`, `recordApplicationStep`, `writeApplicationNote`, `deleteApplication`.
- **Ouverture** : `mailUrls` (lien `mailto:` et Gmail dans le navigateur) et `whatsAppUrl` sont des fonctions pures de `models/ApplicationMessage.ts`. Un lien `mailto:` ne sait pas joindre un fichier : `useApplicationFiles` prépare le CV et la lettre dès l'ouverture de l'écran, pour qu'ils soient sur l'appareil avant que l'autre application passe devant.
- Une annonce sans adresse propose « Chercher dans l'annonce », qui ouvre sa page.

## Audit sécurité (2026-12-24, avant le changement du 2026-12-25)

Corrigés : envoi incertain (C1), envois simultanés (I1), nom et bas de message (une partie de I2), course à la suppression (une partie de I4), commentaires HTML des annonces (M1), contact partiel (M2), effacement des contacts échus (M3), TLS obligatoire hors développement (M4), caractères invisibles (M5). Restent ouverts : voir `docs/backlog.md`.

## Audit sécurité du 2026-12-25 (envoi par le candidat)

0 critique, 0 important, 4 mineurs. Corrigés avec leurs tests : le message proposé est nettoyé avant de partir (titre d'annonce piégé, caractères invisibles), l'id d'une candidature ne sert pas à une autre offre, deux envois simultanés pour la même offre donnent `APPLICATION_ALREADY_EXISTS`, le lien Gmail suit la validité du destinataire. Laissé : `application_id` en `SET NULL`, sans effet tant qu'une offre ne se supprime pas (`ExpiredContactsPurger` efface ce qui resterait).
