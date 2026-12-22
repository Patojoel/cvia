# UC-040 à UC-046 : photo, mise en page et téléchargement du CV

> Mode **light**, sans agents. Écrans validés par le user le 2026-12-22 (page de maquettes, étape 2), ainsi que ses ajouts : formats par pays (Canada, États-Unis, France, Afrique) et retouche photo par l'IA à 3 crédits. PRD : EXP-01 à EXP-03, §5 (coûts), §6 (conventions de CV par région).

## Partie 1 : métier

| N° | En tant que candidat, je veux… | Coût |
|---|---|---|
| UC-040 | ajouter, recadrer, remplacer ou retirer la photo de mon CV | gratuit |
| UC-041 | choisir un modèle de mise en page (Classique, Moderne, Compact, Élégant), avec ou sans photo, avec un aperçu | gratuit |
| UC-042 | télécharger mon CV global en PDF | gratuit (le CV a déjà été payé) |
| UC-043 | télécharger mon CV global en Word (.docx) | gratuit |
| UC-044 | partager le fichier par le partage du téléphone (WhatsApp, e-mail) | gratuit |
| UC-045 | choisir le format du pays visé (Afrique francophone, Afrique anglophone, France, Canada, États-Unis) | gratuit |
| UC-046 | faire retoucher ma photo par l'IA (fond uni, lumière, netteté, tenue professionnelle en option) | 3 crédits |

### Règles

- **R1** Photo : JPEG, PNG ou WebP, 2 Mo au plus, type vérifié sur le contenu. Le téléphone la recadre en carré et la réduit à 600 × 600 px avant l'envoi. Une nouvelle photo remplace l'ancienne et efface sa retouche.
- **R2** Le format décide de ce qui s'affiche, le modèle décide du style ; les deux se combinent librement. Le format est proposé d'après le pays du compte (réglé en base par pays).

  | Format | Photo | Date de naissance, nationalité, situation familiale | Référents | Titre du résumé |
  |---|---|---|---|---|
  | `africa_fr` | si choisie | oui, si remplies | non | Profil |
  | `africa_en` | si choisie | non | oui | Profile |
  | `france` | si choisie | non | non | Profil |
  | `canada` | jamais | jamais | non | Profil / Profile |
  | `usa` | jamais | jamais | non | Summary |

- **R3** Les modèles proposés sont réglés en base par pays (4 partout au lancement). Le choix (modèle, format, photo affichée) est mémorisé sur le compte ; le changer est gratuit.
- **R4** Le CV global gagne des champs facultatifs : date de naissance, nationalité, situation familiale (identité) et une section Référents. Format du document : `schema_version` 2 ; un document de version 1 se lit avec ces champs vides.
- **R5** Le téléchargement (PDF ou Word) est gratuit et demande un CV global. Le PDF pèse moins de 500 Ko et son texte est sélectionnable. Le Word reprend le même contenu dans une mise en page simple et modifiable, sans photo.
- **R6** Les titres du CV (Expériences, Formations…) sont dans la langue choisie au téléchargement (français ou anglais), par défaut la langue de l'application.
- **R7** Retouche : demande une photo ; 3 crédits réservés au lancement, débités quand la photo retouchée est livrée, rendus en cas d'échec. Le visage n'est pas modifié. L'originale est gardée : le candidat choisit laquelle utiliser, et peut revenir à l'autre à tout moment, gratuitement.
- **R8** Une photo remplacée pendant une retouche fait échouer la retouche (crédits rendus) : la retouche ne s'applique jamais à une autre photo que celle envoyée.

## Partie 2 : technique

### Modules

- `Cv` : photo (agrégat `CvPhoto`), champs ajoutés au `CvDocument`, retouche (tâche IA `photo.retouch`, port `IPhotoRetoucher`).
- `Documents` : formats et modèles, choix mémorisé (agrégat `CvLayout`), réglages par pays, rendu (port `ICvRenderer` : QuestPDF pour le PDF et l'aperçu PNG, Open XML SDK pour le Word).

### Tables

| Table | Colonnes | Notes |
|---|---|---|
| `cv_photos` | `user_id` (PK, FK cascade), `content` bytea, `content_type`, `uploaded_at`, `version` | une par compte |
| `cv_photo_retouches` | `user_id` (PK, FK `cv_photos` cascade), `content` bytea, `content_type`, `created_at`, `in_use` | effacée avec une nouvelle photo |
| `cv_layouts` | `user_id` (PK, FK cascade), `template`, `format`, `show_photo`, `updated_at`, `version` | CHECK sur les codes |
| `document_countries` | `country_code` (PK, FK `countries`), `default_format` | données de référence |
| `document_country_templates` | `country_code`, `template` (PK composite), `position` | données de référence |

### Routes (`/api/v1`, authentifiées)

| Méthode | Route | Rôle | Réponse |
|---|---|---|---|
| GET | `/me/cv/photo` | état de la photo : date d'envoi, retouche disponible, retouche utilisée | 200, 404 `CV_PHOTO_NOT_FOUND` |
| GET | `/me/cv/photo/{variant}` | l'image (`current`, `original`, `retouched`), `Cache-Control: private, no-store` | 200 image, 404 |
| PUT | `/me/cv/photo` | envoyer ou remplacer la photo (multipart, champ `photo`, 2 Mo), limiteur `document-user` | 200, 422 `PHOTO_NOT_SUPPORTED` |
| DELETE | `/me/cv/photo` | retirer la photo et sa retouche | 200, 404 |
| PUT | `/me/cv/photo/choice` | utiliser l'originale ou la retouche | 200, 404, 409 `PHOTO_RETOUCH_MISSING` |
| POST | `/me/cv/photo/retouches` | lancer la retouche (3 crédits, `Idempotency-Key`, limiteur `ai-job-user`) | 202, 400, 404, 422 `INSUFFICIENT_CREDITS` |
| GET | `/me/cv/layout` | choix mémorisé (ou proposé d'après le pays), modèles du pays, formats | 200 |
| PUT | `/me/cv/layout` | mémoriser le choix | 200, 422 `CV_TEMPLATE_NOT_AVAILABLE`, `CV_FORMAT_UNKNOWN` |
| GET | `/me/cv/document.pdf`, `/me/cv/document.docx` | le fichier ; paramètres `template`, `format`, `showPhoto`, `language` (`fr`, `en`) ; limiteur `document-user` | 200 fichier, 400, 404 `GLOBAL_CV_NOT_FOUND`, 422 |
| GET | `/me/cv/preview` | l'aperçu PNG de la première page, mêmes paramètres | 200 image, 400, 404, 422 |

### Sécurité (périmètre critique : upload, IA, crédits, propriété)

- Chaque lecture et écriture filtre par `user_id` ; la photo d'un autre compte n'est jamais adressable (aucun id dans les routes).
- Upload borné avant lecture, type par signature ; l'image retouchée renvoyée par l'IA est revérifiée de la même façon.
- Rendu : limiteur `document-user` (CPU) ; aucun texte du candidat n'est interprété (QuestPDF et Open XML écrivent du texte brut).
- La photo part chez le fournisseur IA seulement pour une retouche demandée, avec l'avertissement affiché à l'écran.
- Gemini ne génère pas d'images sur l'offre gratuite (quota à 0, vérifié le 2026-12-22) : la retouche échoue et rembourse tant que la facturation n'est pas activée. En Development et Test, une retouche scénarisée rend la photo telle quelle.

### Auto-audit sécurité (session principale, mode light, 2026-12-22)

0 critique, 0 important. Vérifié : propriété (aucun id dans les routes, E2E « un autre compte ne voit pas la photo »), upload borné avant lecture et type lu sur le contenu (CHECK en base sur le type et la taille), image servie avec son type vérifié et `nosniff`, nom de fichier réduit à des lettres et chiffres ASCII, réservation des crédits avec clé d'idempotence et remboursement si la photo change (R8, E2E), sortie de l'IA revérifiée comme une photo envoyée, aucun texte du candidat dans la consigne de retouche, journaux sans donnée personnelle (jetons et version de la consigne seulement), suppression du compte en cascade (photo, retouche, mise en page).

- m1 (ouvert) : la retouche Gemini rend une image carrée 1024 px (`ImageConfig` 1:1, 1K) ; un PNG très détaillé peut dépasser 2 Mo et être refusé (crédits rendus). À mesurer quand la facturation Gemini sera activée ; si besoin, réencoder en JPEG côté serveur.
- m2 (ouvert) : licence QuestPDF « Community » (gratuite sous 1 M$ de chiffre d'affaires annuel), à revoir avant la production.
- m3 (ouvert) : sur l'offre gratuite de Gemini, les données envoyées peuvent servir à améliorer les modèles (même note que m6 de UC-031 à UC-036) ; l'écran de retouche dit que la photo part au service d'IA.
- m4 (ouvert) : le rendu (PDF, aperçu) se fait dans la requête ; borné par le limiteur `document-user` (200 par heure et par compte). À déplacer dans une tâche de fond si la charge le demande.
