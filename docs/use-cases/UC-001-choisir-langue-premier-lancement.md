# UC-001 : Choisir la langue au premier lancement

**Statut** : partie métier validée (2026-12-20)
**Module** : `Identity`
**Exigence PRD** : `AUTH-04` (écran E01 « Bienvenue », PRD §11)
**En tant que** visiteur qui ouvre l'application pour la première fois, **je veux** choisir la langue de l'interface, **pour** lire la présentation et la suite du parcours dans ma langue.
**Coût en crédits** : 0
**Périmètre critique** : non

---

# Partie 1 : métier (`usecase-writer`)

## Avant et après

- **Avant** : l'application n'a encore jamais été ouverte sur ce téléphone, ou le visiteur n'a pas encore terminé l'écran de bienvenue. Il n'est pas connecté.
- **Après, si tout va bien** : la langue choisie (français ou anglais) s'applique à tout l'écran, tout de suite, et reste retenue sur le téléphone. Le visiteur passe à la connexion (UC-002 ou UC-004). L'écran de bienvenue ne revient plus aux lancements suivants.
- **Après, en cas de refus** : aucun refus possible. Sans choix, la langue proposée reste active.

## Règles

| # | Règle (refus d'abord) | Exemple | Source |
|---|---|---|---|
| R1 | Seules les langues d'interface disponibles sont proposées : français et anglais au MVP. | Téléphone en portugais : le choix reste entre français et anglais. | PRD §3, §6 |
| R2 | La langue proposée d'office est celle du téléphone si c'est le français ou l'anglais. Sinon, le français est proposé. | Téléphone en anglais : l'écran s'ouvre en anglais. Téléphone en espagnol : l'écran s'ouvre en français. | `AUTH-04` ; repli en français : décision 2026-12-20 |
| R3 | Le choix change la langue de l'écran immédiatement, sans rechargement ni réseau. | Le visiteur touche « English » hors connexion : la présentation passe en anglais. | PRD §7 (réseau instable) |
| R4 | Le choix est retenu sur le téléphone et devient la langue du compte à sa création (UC-003, UC-004). | Choix « anglais », puis inscription : le compte a l'anglais comme langue d'interface. | PRD §9 (`UiLanguage`) |
| R5 | L'écran de bienvenue présente l'application en 3 diapositives, une par promesse : CV global, CV adapté à une offre (lien, capture, texte), paiement en Mobile Money. Le visiteur peut les faire défiler ou les passer. | Le visiteur passe directement à la connexion depuis la première diapositive. | PRD §11 E01 ; contenu et « passer » : décision 2026-12-20 |
| R6 | Un visiteur déjà connecté ne revoit pas l'écran de bienvenue : il arrive sur l'accueil. | Réouverture de l'application avec une session valide : accueil (E04). | décision 2026-12-20 |
| R7 | La langue de l'interface ne fixe pas la langue des CV. | Interface en anglais, CV en français : possible. | PRD §6 |
| R8 | Si l'application est ouverte depuis un lien de parrainage, le code parrain du lien est retenu sur le téléphone, sans vérification, jusqu'à la création du compte (UC-003, UC-004). Un nouveau lien remplace le code retenu. | Ouverture par le lien d'Awa : son code est retenu, puis transmis à l'inscription. | `PAY-04` ; décision du user 2026-12-20 |

## Déroulement

1. Le visiteur ouvre l'application. L'écran s'affiche dans la langue proposée (R2). Le code parrain du lien éventuel est retenu (R8).
2. Il change la langue s'il le souhaite (R3).
3. Il fait défiler les diapositives ou les passe (R5).
4. Il continue vers la connexion. Le choix est retenu (R4).

## Étapes de l'objet

Sans objet : rien n'est créé côté serveur. La langue et le code parrain vivent sur le téléphone jusqu'à la création du compte.

## Pays et langue

Le pays n'est **pas** choisi ici : il se choisit sur l'écran de connexion, avec l'indicatif (E02, UC-002 et UC-004). La liste des langues d'interface est la même partout. Les textes de la présentation existent en français et en anglais, jamais en dur.

## Scénarios

**S1 (R2) : la langue du téléphone est proposée**
- Étant donné un téléphone réglé en anglais et une première ouverture
- Quand l'application s'ouvre
- Alors l'écran de bienvenue est en anglais

**S2 (R1, R2) : repli sur le français**
- Étant donné un téléphone réglé en espagnol
- Quand l'application s'ouvre
- Alors l'écran de bienvenue est en français, et seuls le français et l'anglais sont proposés

**S3 (R3) : changement immédiat, même hors connexion**
- Étant donné l'écran de bienvenue en français et aucun réseau
- Quand le visiteur choisit l'anglais
- Alors tout l'écran passe en anglais

**S4 (R4) : le choix survit à la fermeture**
- Étant donné un visiteur qui a choisi l'anglais puis fermé l'application sans s'inscrire
- Quand il la rouvre
- Alors l'écran de connexion s'affiche en anglais, sans repasser par la bienvenue

**S5 (R5) : passer la présentation**
- Étant donné la première diapositive affichée
- Quand le visiteur choisit de passer
- Alors l'écran de connexion s'affiche

**S6 (R6) : utilisateur déjà connecté**
- Étant donné un utilisateur dont la session est encore valide
- Quand il ouvre l'application
- Alors il arrive directement sur l'accueil

**S7 (R7) : langue des CV indépendante**
- Étant donné une interface en anglais
- Quand l'utilisateur crée plus tard un CV en français
- Alors le CV est en français et l'interface reste en anglais

**S8 (R8) : ouverture par un lien de parrainage**
- Étant donné un lien de parrainage portant le code d'Awa
- Quand le visiteur ouvre l'application par ce lien
- Alors le code d'Awa est retenu sur le téléphone et sera transmis à la création du compte

## Hors périmètre

- Le choix du pays (UC-002, UC-004) et le changement de langue ou de pays depuis le profil (UC-007).
- La vérification du code parrain et la récompense du parrain : module `Referral` (phase 3, `PAY-04`).
- Le contenu de l'accueil (solde, score, derniers CV) : autres modules.
- D'autres langues (portugais, arabe) et l'écriture de droite à gauche : plus tard (PRD §6).

## Questions ouvertes

| Question | Recommandation | Réponse du user |
|---|---|---|
| Quels textes et images pour les 3 diapositives de présentation ? Le PRD ne les donne pas. | Une diapositive par promesse : CV global, CV adapté à une offre (lien, capture, texte), paiement en Mobile Money. Textes à valider en FR et EN. | Recommandation retenue par défaut (2026-12-20), à revoir si besoin |
| Langue proposée quand le téléphone n'est ni en français ni en anglais ? | Français (vague 1 au Cameroun, bilingue). | Recommandation retenue par défaut (2026-12-20), à revoir si besoin |
| Où vit le code parrain d'un lien avant l'inscription ? | Sur le téléphone, transmis à la création du compte. | Décision du user (2026-12-20) : lien retenu sur le téléphone, rattaché à la création du compte |

---

# Partie 2 : conception (`backend-architecture`)

**Statut** : conception proposée le 2026-12-20, en attente de l'accord du user. Ce qui est commun aux fiches UC-001 à UC-006 est dans `docs/use-cases/UC-001-006-identity-conception-commune.md`.

## Agrégat

Sans objet : rien n'est écrit côté serveur (« Étapes de l'objet » : sans objet). Le cas d'usage est **entièrement dans le front**.

## Où vit chaque règle

| Règle | Place | Détail |
|---|---|---|
| R1 | front | les langues proposées sont `fr` et `en` (`lib/i18n`). Le backend refuse toute autre valeur de `uiLanguage` (400) dans `POST /auth/otp/request` (UC-002) et `GET /auth/google/start` (UC-004). |
| R2 | front | `navigator.languages` : la première langue qui commence par `fr` ou `en`, sinon `fr`. |
| R3 | front | changement de locale react-intl sans rechargement ; toutes les traductions sont dans le bundle. |
| R4 | front, puis backend | la langue est gardée en local (`localStorage`, clé `cvia.uiLanguage`), puis envoyée avec la demande de code (`uiLanguage`, gardée sur le code OTP) ou avec le départ Google (`language`, gardée dans le cookie `cvia_google`). Elle devient `users.ui_language` à la création du compte (UC-003, UC-004). |
| R5 | front | carrousel de 3 diapositives et bouton « Passer » ; un drapeau local `cvia.welcomeSeen` évite de revoir la bienvenue (S4). |
| R6 | front + `GET /api/v1/me` | au lancement, `GET /me` : 200 → accueil ; 401 → un renouvellement (`POST /auth/session/refresh`), puis `GET /me` de nouveau ; toujours 401 → bienvenue ou connexion selon `cvia.welcomeSeen`. Contrat dans UC-003 (partie 2) et dans la conception commune (§12). |
| R7 | sans objet ici | la langue du CV est un autre champ (module `Cv`) ; `UiLanguage` n'est jamais lu pour un CV. |
| R8 | front, puis backend | paramètre `ref` du lien de parrainage (`/?ref=AWA123`), gardé en local (`cvia.referralCode`) et remplacé par un nouveau lien. Le front l'écarte s'il ne respecte pas `^[A-Za-z0-9]{1,32}$` (question Q13 de la conception commune). Il est envoyé tel quel à la création du compte (`referralCode` de `POST /auth/otp/verify` et de `GET /auth/google/start`), sans vérification. |

## Contrat

Aucun endpoint propre. Lecture utilisée : `GET /api/v1/me` (R6), décrite dans UC-003.

## Tâche de fond, ports, événements, crédits

Sans objet.

## Pas d'écriture

Aucun lot backend. Côté front (session principale) : détection de la langue (R2), persistance locale (R4, R8), drapeau de bienvenue (R5), test `GET /me` au lancement (R6). Tests Vitest : S1 à S8, avec un faux `navigator.languages` et une fausse passerelle de session.

## Questions techniques

Aucune propre à ce cas d'usage (voir Q13 de la conception commune pour le format du code parrain).
