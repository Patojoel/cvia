# UC-038 et UC-039 : créer son premier CV, étape par étape

Validé par le user le 2026-12-24 : variante A de la maquette « Premier CV guidé » (étape par étape), création **gratuite**, à la place des 12 questions guidées (UC-031, 3 crédits). Mode light. Écrans pensés pour des personnes peu à l'aise avec un téléphone.

## Partie 1 : métier

| N° | En tant que candidat, je veux… | Coût |
|---|---|---|
| UC-038 | créer mon premier CV en touchant des réponses, une question par écran, sans IA | gratuit |
| UC-039 | choisir parmi des réponses de mon pays (métiers, tâches, atouts, villes, diplômes, langues) au lieu d'écrire | gratuit |

### Règles

| # | Règle | Exemple |
|---|---|---|
| R1 | À la première connexion, l'identité est demandée avant tout le reste : nom, métier recherché, ville, téléphone. L'e-mail et la photo sont facultatifs. | Awa donne son nom, touche « Comptable » puis « Douala » ; son numéro est déjà rempli. |
| R2 | L'identité n'est demandée qu'une fois : elle est reprise par la création, par l'import et par tout nouveau CV. | Awa importe un vieux CV sans téléphone : son numéro y est déjà. |
| R3 | Chaque réponse est gardée tout de suite (brouillon, UC-031 R2). On quitte et on reprend au même endroit. | Awa ferme l'application à « Études » ; elle y revient. |
| R4 | Créer le CV est gratuit et n'appelle pas l'IA : le CV contient exactement les réponses du candidat. | Solde 5 avant, solde 5 après. |
| R5 | Un CV sans nom est refusé : `CV_DRAFT_INCOMPLETE` (422). | |
| R6 | Un seul CV global par compte : `GLOBAL_CV_EXISTS` (409). Le même envoi répété (réseau coupé) rend le même CV, sans erreur. | Awa touche deux fois « Voir mon CV » : un seul CV. |
| R7 | Les réponses proposées dépendent du pays du compte et de la langue du CV. Aucune proposition : on écrit sa réponse. | Compte du Cameroun en français : « BEPC », « Probatoire ». |
| R8 | On ne coche que ce qui est vrai : rien n'est coché d'avance ni ajouté en silence (R5 du PRD). | |
| R9 | Celui qui n'a jamais travaillé passe les écrans du travail ; aucune case vide n'apparaît sur son CV. | |
| R10 | Celui qui a déjà un CV l'importe (3 crédits, UC-034), à la première connexion ou plus tard, puis vérifie les mêmes étapes déjà remplies. | |
| R11 | « Plus tard » ouvre l'accueil ; l'accueil propose de continuer. | |
| R12 | Supprimer son CV global (UC-037) garde l'identité pour le prochain CV. Supprimer son compte efface tout. | Remplace UC-037 R1 pour le brouillon. |

### Parcours

1. **Bienvenue** (étapes Nom, Métier, Contact, Photo), puis « Avez-vous déjà un CV ? » : Non, je le crée (gratuit) ; Oui, j'en ai un (3 crédits) ; Plus tard.
2. **Création** (étapes Travail, Études, Atouts, Langues, Modèle). Travail : déjà travaillé ? ; quel travail et chez qui ; années ; tâches à cocher ; résumé avec Corriger ou Ajouter un travail.
3. **Import** : photo ou fichier, lecture, puis les étapes de la création remplies, « Oui, c'est ça » ou « Corriger ».
4. **Fin** : le CV en grand, Télécharger, puis « Vous avez vu une offre ? ». Une fois le CV téléchargé, on passe à l'accueil, qui dit où est le fichier (et permet de revenir à l'offre, si l'on en venait) ; « Aller à l'accueil » y mène aussi sans télécharger (demande du user, 2026-12-24).

L'aperçu du CV reste en haut et montre la dernière réponse ; un bouton lit la question à voix haute.

### Hors périmètre

- Projets, bénévolat, centres d'intérêt et résumé : dans l'éditeur (UC-036), proposés par les conseils du score.
- UC-063 (questions puis CV adapté en une fois, 4 crédits) : sans CV, une offre envoie vers cette création gratuite, puis revient à l'offre pour l'adapter (3 crédits).

## Partie 2 : technique

### Écriture

| Élément | Choix |
|---|---|
| Route | `POST /api/v1/me/cv`, corps `{ id, document }` ; 201 `{ globalCvId, version }`, 409 `GLOBAL_CV_EXISTS`, 422 `CV_DRAFT_INCOMPLETE` ou `CV_DOCUMENT_INVALID` |
| Commande | `CreateGlobalCv` (`Application/Cv`) : le front donne l'id (UUID v7) ; même compte et même id : le CV existant est rendu (R6) |
| Domaine | `GlobalCv.CreateByHand` refuse un document sans nom (R5) ; `CvDraft.KeepOnly` (R12) |
| UC-037 | `DeleteGlobalCv` garde un brouillon réduit au nom, au métier, à la ville, au téléphone et à l'e-mail (la date de naissance, la nationalité et la situation de famille sont oubliées), et efface les imports |

### Lecture

| Élément | Choix |
|---|---|
| Route | `GET /api/v1/me/cv/choices?language=fr` : `{ occupations[{ title, feminineTitle, tasks[], skills[] }], cities[], degrees[], languages[] }` |
| Query | `GetMyCvChoices` : pays du compte par `GetMeQuery` ; deux lectures d'une table chacune (LINQ) |

### Tables (données de référence, sans `user_id`)

| Table | Colonnes |
|---|---|
| `occupations` | country_code, language, position (clé des trois), title, feminine_title (nullable), tasks text[], skills text[] |
| `cv_choice_lists` | country_code, language, kind (clé des trois ; `cities`, `degrees`, `languages`), choices text[] |

FK `countries` en RESTRICT, CHECK de la langue et du genre. Seed : Cameroun, français et anglais, 31 métiers.

### Routes gardées, plus appelées par le front

`POST /me/cv/draft/complete` (UC-031, 3 crédits) et la création depuis le brouillon d'UC-063. À retirer quand aucune application installée ne les appelle.

### Front

- `/app/welcome` : la partie Bienvenue. Une page de l'espace y renvoie tant que le compte n'a ni CV global ni identité complète ; jamais sur une erreur de lecture, ni depuis le profil.
- `/app/cv/guided` : la création ; `?offer=` ramène à l'offre. `/app/cv/imports/:importId` : les mêmes étapes, remplies par l'import.
- L'étape de reprise vient du brouillon tel qu'il a été lu, jamais de ce que l'on tape : l'écran ne change qu'en touchant un bouton.
- L'étape atteinte est dans le brouillon (`identity.name`, `work.tasks`…) ; une étape inconnue (ancien parcours) reprend à la première étape incomplète.

### Sécurité

- `UserId` du jeton seulement ; un id déjà pris par un autre compte répond 409 sans rien dire de lui.
- Bornes du document vérifiées par le domaine. Les réponses proposées sont publiques et sans donnée personnelle.
