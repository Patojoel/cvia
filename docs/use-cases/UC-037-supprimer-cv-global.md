# UC-037 Supprimer son CV global, et l'éditeur avec aperçu en direct

Validé par le user le 2026-12-22 (maquettes de l'étape 4 du canevas « CV IA : maquettes du module CV », avec les propositions de l'étape 3). Mode light, sans agents.

> **Depuis le 2026-12-24** (UC-038 R12) : le nom, le métier, la ville, le téléphone et l'e-mail sont gardés pour le prochain CV ; tout le reste du brouillon et les CV importés sont effacés. La création à la main de R3 existe : c'est UC-038.

## Partie 1 : métier

**En tant que** candidat, **je veux** supprimer mon CV global **pour** repartir de zéro.

### Règles

| # | Règle | Exemple |
|---|---|---|
| R1 | Supprimer le CV global efface le CV, sa photo (originale et retouchée), le brouillon du parcours guidé et la mise en page choisie. | Awa supprime son CV : sa photo et son modèle « Moderne » disparaissent aussi. |
| R2 | Gratuit. Les crédits dépensés pour créer le CV (ou retoucher la photo) ne sont pas rendus. | Solde 2 avant, solde 2 après. |
| R3 | Le candidat peut ensuite créer un nouveau CV global : questions guidées ou import (3 crédits), saisie à la main (gratuite). | |
| R4 | Confirmation par un bouton rouge dans une feuille du bas, qui dit ce qui est effacé. | |
| R5 | Sans CV global, rien à supprimer : refus `GLOBAL_CV_NOT_FOUND` (404). | |
| R6 | Aucun historique des versions n'est gardé (il n'en existe pas encore). | |

### Écrans liés (front seulement, même livraison)

- **E08 en lecture** : aperçu du CV, nom, poste, date d'enregistrement, score ; Modifier et Supprimer à côté ; une ligne par section ; conseils repliés.
- **Modifier** (`/app/cvs/edit`) : l'éditeur avec aperçu en direct (onglets Modifier et Aperçu sur téléphone, côte à côte sur ordinateur). L'enregistrement automatique (UC-036) est remplacé par un bouton **Enregistrer** ; les modifications non enregistrées restent sur le téléphone (localStorage, effacées à l'enregistrement, à l'abandon et à la suppression) ; quitter avec des changements demande « Enregistrer » ou « Quitter sans enregistrer ».
- **Mise en page** (`/app/cvs/layout`) : modèle, format, photo et langue des titres sur un seul écran, avec l'aperçu exact du serveur, le PDF, le Word et le partage. Remplace les pages Format, Modèle et Télécharger.
- **Retouche** : le résultat s'affiche sur le CV, onglets Originale et Retouchée, « Garder cette photo ».
- **Densité** : marges d'écran 12 px, écarts 12 px entre blocs, 12 px entre champs, plus de carte dans une carte.

## Partie 2 : technique

| Élément | Choix |
|---|---|
| Route | `DELETE /api/v1/me/cv` → 200 `{ isDeleted: true }` ; 404 `GLOBAL_CV_NOT_FOUND` ; 409 sur version dépassée |
| Commande | `DeleteGlobalCv` (`Application/Cv`) : `GlobalCv`, `CvPhoto` et `CvDraft` du compte dans la même transaction |
| Événement | `GlobalCvDeleted` (`cv.global_cv_deleted`, outbox) émis par `GlobalCv.Delete` |
| Abonné | `Documents` : `WhenGlobalCvDeleted` (consommateur `documents.forget_layout`) → `ForgetCvLayout`, idempotent (rien à oublier : `isForgotten: false`) |
| Tables | aucune nouvelle, aucune migration |
| Aperçu en direct (front) | `documents/models/CvPaper.ts` reprend `CvFormats.Apply`, `CvContent`, `CvTheme` et les titres de `CvTitles.resx` ; `CvPaper.tsx` dessine la page A4 (595 × 842) à l'échelle. Le PDF reste la référence. |

### Tests

- Unit : `GlobalCvTests` (l'événement porte le CV, le compte, l'heure et son `Type`).
- E2E (`CvDocumentsTests`) : suppression complète (CV 404, photo 404, mise en page revenue au défaut du pays après le relais, brouillon vide, solde inchangé) ; 404 sans CV ; un autre compte n'est jamais touché.
- Front : thunk et relecture (404 après suppression), `changedSection`, copie locale, résumé E08, règles de l'aperçu.

### Auto-audit sécurité (mode light)

- Propriété : la route n'a pas d'identifiant, le `UserId` vient du jeton ; chaque dépôt filtre par `user_id`.
- Course : une tâche `cv.compose` ou `cv.import` qui se termine après la suppression recrée un CV (payé) ; une retouche en cours échoue (photo absente) et rend ses crédits.
- Données personnelles : la copie locale non enregistrée contient le CV ; elle reste sur l'appareil du candidat et s'efface à l'enregistrement, à l'abandon et à la suppression. Elle survit à une déconnexion (m1, ouvert).
