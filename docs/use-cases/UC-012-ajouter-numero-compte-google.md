# UC-012 : Ajouter et vérifier un numéro sur un compte Google

**Statut** : terminé le 2026-12-21 (métier et conception validés le 2026-12-21)
**Module** : `Identity` (crédits offerts donnés plus tard par `Billing`)
**Exigence PRD** : `AUTH-01`, `AUTH-03` (écrans : profil E20, ligne « Numéro de téléphone » ; rappel sur l'accueil E04)
**En tant que** utilisateur connecté avec Google et sans numéro, **je veux** ajouter mon numéro de téléphone et le prouver par un code OTP, **pour** pouvoir recevoir les crédits offerts et payer.
**Coût en crédits** : 0. Ce cas d'usage n'écrit aucun crédit : il annonce « numéro vérifié », et `Billing` offrira les 10 crédits si ce numéro n'en a jamais reçu.
**Périmètre critique** : oui (authentification par OTP, données personnelles)

Deux gestes, comme UC-002 et UC-003 : demander le code, puis le saisir. Ils forment une seule action pour l'utilisateur (prouver son numéro) et tiennent dans une seule fiche, comme UC-008 et UC-009. Le PRD n'est pas dans le dépôt : les règles reprennent UC-002 et UC-003, les écarts sont marqués `[HYPOTHÈSE]`.

---

# Partie 1 : métier

## Avant et après

- **Avant** : l'utilisateur est connecté. Son compte n'a pas de numéro (compte créé avec Google, UC-004).
- **Après, si tout va bien** : le numéro, au format E.164, est celui du compte et il est vérifié. Le profil l'affiche, en partie masqué. Le fait « numéro vérifié » est annoncé. L'utilisateur peut désormais aussi se connecter avec ce numéro (UC-002, UC-003). Il reste connecté, et ses autres sessions ne changent pas.
- **Après, en cas de refus** : le compte reste sans numéro. Aucun fait n'est annoncé et aucun crédit n'est offert.

## Règles

| # | Règle (refus d'abord) | Exemple | Source |
|---|---|---|---|
| R1 | Seul un compte sans numéro peut en ajouter un. Changer de numéro est un autre cas d'usage. | Compte créé par numéro : la ligne du profil affiche le numéro, sans action. | `[HYPOTHÈSE]` |
| R2 | Le pays de l'indicatif se choisit parmi les pays actifs. Le numéro doit être valide pour ce pays. Le pays du compte ne change pas. | Compte camerounais, numéro +237… : accepté. Pays désactivé : absent de la liste. | UC-002 R1, R2 ; pays inchangé `[HYPOTHÈSE]` (le pays se change en UC-007b) |
| R3 | Les limites d'envoi sont celles de la connexion : renvoi après 60 s, 5 codes par numéro sur 60 min, 10 codes par appareil sur 60 min. Un numéro bloqué ne reçoit aucun code. | Code envoyé à 10 h 00 min 00 s : renvoi refusé à 59 s, accepté à 60 s. | UC-002 R4 à R7 |
| R4 | Le code a 6 chiffres, reste valable 5 minutes et ne sert qu'une fois. Un nouveau code annule le précédent. | Envoyé à 10 h 00 : accepté à 10 h 04 min 59 s, refusé à 10 h 05 min 00 s. | UC-002 R8, UC-003 R4, R5 |
| R5 | Un code faux est refusé et les tentatives restantes sont affichées. Au 3e code faux, le code est annulé et le numéro est bloqué 15 minutes, pour la connexion comme pour l'ajout. | 3e code faux à 10 h 00 : tout est refusé jusqu'à 10 h 15 min 00 s. | UC-003 R1, R2 |
| R6 | Un code demandé pour ajouter un numéro ne sert qu'à l'ajout, au même compte. Un code demandé pour se connecter ne permet pas l'ajout, et inversement. Ce refus ne compte pas comme une erreur (pas de blocage). | Code de connexion reçu sur ce numéro, saisi dans l'ajout : refusé comme un code expiré, sans tentative décomptée. | `[HYPOTHÈSE]` (sécurité) |
| R7 | Si le numéro est déjà celui d'un autre compte, l'ajout est refusé **après** le bon code, jamais avant. L'écran invite à se connecter avec ce numéro. Les deux comptes ne sont pas fusionnés. | Numéro d'Awa, déjà inscrite par numéro, ajouté à son compte Google : bon code, puis refus « numéro déjà utilisé ». | `[HYPOTHÈSE]` (comme UC-004 R4 : ne pas lier en silence) ; refus après le code : ne révèle pas qui est inscrit (UC-002 R10) |
| R8 | La vérification annonce « numéro vérifié ». Les 10 crédits ne sont offerts que si ce numéro n'en a jamais reçu ; la décision revient à `Billing`. | Numéro jamais crédité : `Billing` offrira 10 crédits. Numéro d'un compte supprimé déjà crédité : aucun crédit. | `AUTH-03` ; UC-004 Q « crédits offerts » (décision du user 2026-12-20) |
| R9 | Le message (SMS ou WhatsApp) part dans la langue du compte. | Compte en anglais, téléphone en français : SMS en anglais. | UC-007a R9 (décision du user 2026-12-21) |
| R10 | Le canal est l'un des canaux actifs du pays ; le SMS est proposé d'office. | WhatsApp inactif au Cameroun : SMS seul. | UC-002 R9 |
| R11 | Si l'envoi échoue, l'utilisateur le sait tout de suite. La demande ratée ne compte ni dans le délai ni dans les limites. | Fournisseur SMS en panne : message d'échec, nouvel essai aussitôt. | UC-002 R11 |
| R12 | Si le réseau coupe après une vérification réussie, la même saisie renvoyée réussit encore, sans nouveau code et sans seconde annonce. | Validation réussie, réponse perdue, renvoi du même code : numéro affiché, « numéro vérifié » annoncé une seule fois. | UC-003 R11 ; `[HYPOTHÈSE]` (le compte a déjà ce numéro : succès) |
| R13 | Tant que le compte n'a pas de numéro, l'accueil affiche un rappel « Ajoutez votre numéro » qui ouvre la même feuille. Il disparaît dès que le numéro est ajouté. Il ne se ferme pas : c'est un état qui demande quelque chose à l'utilisateur. | Compte Google sans numéro : rappel sur l'accueil. Numéro ajouté : plus de rappel. | décision du user 2026-12-21 (Q5) ; rappel non refermable `[HYPOTHÈSE]` |

## Ce que l'écran dit en cas de refus

| Cas | Pourquoi | Quoi faire ensuite |
|---|---|---|
| Numéro invalide (R2) | le numéro ne correspond pas au format du pays choisi | vérifier le numéro ou le pays |
| Renvoi trop tôt, trop de demandes (R3) | un code vient d'être envoyé, ou trop de codes en une heure | attendre (délai affiché) |
| Numéro bloqué (R3, R5) | trop de codes faux | attendre la fin du délai (temps restant affiché) |
| Code faux (R5) | le code ne correspond pas | ressaisir ; tentatives restantes affichées |
| Code expiré ou plus valable (R4, R6) | le code a plus de 5 minutes, ou il a été remplacé | demander un nouveau code |
| Numéro déjà utilisé (R7) | un autre compte utilise ce numéro | se déconnecter et se connecter avec ce numéro |
| Envoi impossible (R11) | le message n'a pas pu partir | réessayer, ou choisir l'autre canal s'il existe |
| Réseau coupé | la demande n'a pas atteint le service | vérifier la connexion ; la saisie reste affichée, elle repart d'un geste |

## Déroulement

1. Dans le profil (E20), ou depuis le rappel de l'accueil (R13), l'utilisateur sans numéro touche « Ajouter un numéro ». Une feuille s'ouvre.
2. Il choisit le pays (R2), saisit son numéro et le canal s'il y en a deux (R10), puis demande le code.
3. Le service contrôle le compte (R1), le numéro (R2) et les limites (R3). Le code part dans la langue du compte (R9).
4. La feuille passe à la saisie du code, avec le numéro en partie masqué et le compte à rebours de renvoi.
5. La vérification part au 6e chiffre. Le service contrôle le code (R4 à R6), puis l'unicité du numéro (R7).
6. Le numéro devient celui du compte. « Numéro vérifié » est annoncé (R8). La feuille se ferme, le profil affiche le numéro et le rappel de l'accueil disparaît.

Le parcours de paiement (`Billing`) renverra aussi vers cette feuille ; ce renvoi s'écrira avec lui.

## Étapes de l'objet

| Étape | Demandée par | Confirmée par | Possible depuis | Informations à garder |
|---|---|---|---|---|
| Code d'ajout envoyé | utilisateur | service | compte sans numéro, numéro non bloqué, limites respectées | numéro E.164, compte demandeur, appareil, canal, heure |
| Code d'ajout utilisé | utilisateur | service | code envoyé, valable, même compte | heure d'utilisation |
| Numéro ajouté | utilisateur (bon code) | service | code utilisé, numéro libre | numéro E.164 vérifié, date de vérification |

## Pays et langue

Varient : les pays et leurs indicatifs, les canaux actifs par pays (en base), la langue du message (celle du compte). Ne varient pas : 6 chiffres, 5 minutes, 3 tentatives, 15 minutes de blocage, 60 s entre deux envois. Le pays du compte ne change pas (R2).

## Scénarios

**S1 (R1) : compte qui a déjà un numéro**
- Étant donné un compte créé par numéro
- Quand il demande un code d'ajout
- Alors la demande est refusée et aucun code ne part

**S2 (R2) : numéro invalide**
- Étant donné un compte Google sans numéro
- Quand il demande un code pour un numéro trop court pour le Cameroun
- Alors la demande est refusée et aucun code ne part

**S3 (R3) : renvoi trop tôt**
- Étant donné un code d'ajout envoyé à 10 h 00 min 00 s
- Quand l'utilisateur en redemande un à 10 h 00 min 59 s
- Alors la demande est refusée, avec 1 s restante

**S4 (R4, R8) : ajout réussi**
- Étant donné un code d'ajout envoyé à 10 h 00 au numéro +237 6 90 00 00 01, libre
- Quand l'utilisateur saisit le bon code à 10 h 04 min 59 s
- Alors le numéro est celui du compte, vérifié, et « numéro vérifié » est annoncé une fois

**S5 (R4) : code expiré**
- Étant donné le même code
- Quand l'utilisateur le saisit à 10 h 05 min 00 s
- Alors il est refusé et le compte reste sans numéro, sans tentative décomptée

**S6 (R5) : troisième erreur**
- Étant donné 2 codes faux déjà saisis
- Quand l'utilisateur saisit un 3e code faux
- Alors le numéro est bloqué 15 minutes, pour l'ajout comme pour la connexion

**S7 (R6) : code de connexion refusé pour l'ajout**
- Étant donné un code de connexion envoyé à ce numéro (UC-002)
- Quand l'utilisateur le saisit dans l'ajout
- Alors il est refusé et le compte reste sans numéro, sans tentative décomptée

**S8 (R6) : code d'un autre compte**
- Étant donné un code d'ajout demandé par le compte A pour un numéro
- Quand le compte B saisit ce code pour ce numéro
- Alors il est refusé

**S9 (R7) : numéro déjà inscrit**
- Étant donné un numéro qui a déjà son propre compte
- Quand l'utilisateur Google saisit le bon code d'ajout pour ce numéro
- Alors l'ajout est refusé « numéro déjà utilisé », aucun fait n'est annoncé, et les deux comptes restent inchangés

**S10 (R9) : langue du message**
- Étant donné un compte en anglais et un téléphone en français
- Quand l'utilisateur demande un code d'ajout
- Alors le SMS part en anglais

**S11 (R12) : réponse perdue**
- Étant donné un ajout réussi dont la réponse n'est pas arrivée
- Quand le même téléphone renvoie la même saisie
- Alors elle réussit, le numéro reste celui du compte, et « numéro vérifié » n'a été annoncé qu'une fois

**S12 (connexion ensuite par le numéro)**
- Étant donné un compte Google qui vient d'ajouter son numéro
- Quand l'utilisateur se déconnecte puis se connecte avec ce numéro (UC-002, UC-003)
- Alors il retrouve le même compte, sans en créer un second

**S13 (R13) : rappel sur l'accueil**
- Étant donné un compte Google sans numéro
- Quand il ouvre l'accueil, puis ajoute son numéro
- Alors le rappel est affiché, puis disparaît une fois le numéro ajouté

## Hors périmètre

- Changer ou retirer le numéro d'un compte qui en a déjà un.
- Fusionner deux comptes, lier Google à un compte existant (UC-013).
- L'écriture des 10 crédits offerts : `Billing`, en réponse à « numéro vérifié ».
- L'obligation d'avoir un numéro avant de payer ou de recevoir des crédits : s'écrit avec `Billing`.
- Changer le pays du compte (UC-007b).

## Questions ouvertes

| # | Question | Recommandation | Réponse du user |
|---|---|---|---|
| Q1 | Numéro déjà utilisé par un autre compte : refuser, ou fusionner les deux comptes ? | Refuser après le bon code (R7). La fusion reviendra plus tard, éventuellement par UC-013 dans l'autre sens : se connecter par numéro, puis lier Google. | Décision du user (2026-12-21) : refuser après le code |
| Q2 | Le pays du numéro peut-il différer de celui du compte ? | Oui, parmi les pays actifs, sans changer le pays du compte (R2). Au lancement, seul le Cameroun est actif : la question ne se pose pas encore. | Décision du user (2026-12-21) : oui, pays du compte inchangé |
| Q3 | Le blocage de 15 minutes après 3 codes faux est-il commun à l'ajout et à la connexion ? | Oui, il vise le numéro (R5) : un seul compteur, rien à contourner en passant par l'autre écran. | Décision du user (2026-12-21) : commun au numéro |
| Q4 | Faut-il redemander les conditions d'utilisation ? | Non : elles ont été acceptées à la création du compte Google. | Recommandation retenue par défaut (2026-12-21) |
| Q5 | Où se trouve l'entrée : seulement dans le profil, ou aussi un rappel sur l'accueil ? | Profil seulement pour l'instant ; `Billing` ajoutera le rappel quand les crédits offerts existeront. | Décision du user (2026-12-21) : profil **et** rappel sur l'accueil (R13) |

---

# Partie 2 : conception

**Statut** : validée par le user le 2026-12-21. Écrite par la session principale (pas d'agent, décision du user).

## Agrégats

Deux agrégats, comme UC-003 : le code (`OneTimeCode`) et le compte (`User`). Ils sont écrits dans la même transaction, comme dans UC-003 (exception déjà validée, conception commune Q1).

- **Le code sait pour qui il a été demandé.** `OneTimeCodeContext` gagne `RequestedBy` (`Guid?`) : `null` pour un code de connexion (UC-002), l'id du compte pour un code d'ajout.
- `OneTimeCode.Verify(..., requestedBy)` compare `RequestedBy` juste après l'appareil, avant toute autre règle. Un écart lève `OtpExpired` **sans rien enregistrer** (R6), comme un appareil différent (UC-003 R12). `SignInWithOtp` passe `null`, si bien qu'un code d'ajout ne connecte personne.
- Le reste du code ne change pas : un seul dernier code par numéro, quel que soit son usage. Les limites (R3) et le blocage (R5, Q3) restent donc communs au numéro.
- **`User`**
  - `_phoneNumber` devient modifiable.
  - `EnsureCanAddPhoneNumber()` lève `PhoneNumberAlreadySet` si le compte a déjà un numéro (R1).
  - `AddVerifiedPhoneNumber(phone, fingerprint, now)` renvoie un booléen :

    | Le compte a… | Résultat |
    |---|---|
    | aucun numéro | le numéro est enregistré avec `PhoneNumberVerified` ; renvoie `true` |
    | déjà ce numéro (rejeu, R12) | rien ne change, aucun événement ; renvoie `false` |
    | un autre numéro | `PhoneNumberAlreadySet` (R1) |
- Le pays du compte ne change jamais (R2, Q2).

| Règle | Place | Erreur |
|---|---|---|
| R1 | `User.EnsureCanAddPhoneNumber`, à la demande ; `AddVerifiedPhoneNumber`, à la vérification | 422 `PHONE_NUMBER_ALREADY_SET` |
| R2 | `Country.EnsureAvailable`, `ParsePhoneNumber`, `EnsureChannel` (existants, UC-002) | 422 `COUNTRY_NOT_AVAILABLE`, `PHONE_NUMBER_INVALID`, `OTP_CHANNEL_UNAVAILABLE` (existants) |
| R3 | `OneTimeCodeIssuance.Issue`, inchangé | 422 `PHONE_NUMBER_LOCKED`, `OTP_RESEND_TOO_EARLY`, `OTP_TOO_MANY_REQUESTS` (existants) |
| R4, R5 | `OneTimeCode.Verify`, inchangé | 422 `OTP_EXPIRED`, `OTP_NO_LONGER_VALID`, `OTP_INVALID`, `PHONE_NUMBER_LOCKED` (existants) |
| R6 | `OneTimeCode.Verify` : `RequestedBy` différent de celui qui vérifie, rien n'est enregistré | 422 `OTP_EXPIRED` |
| R7 | handler, **après** `Verify` : `FindByPhone` trouve un autre compte, la transaction est annulée et le code reste intact | 422 `PHONE_NUMBER_TAKEN` (nouveau) ; une course perdue sur `ux_users_phone_number` donne 409 générique |
| R8 | `AddVerifiedPhoneNumber` enregistre `PhoneNumberVerified` (événement existant) | |
| R9 | handler : langue du message = `user.Language`, jamais celle de la requête | |
| R10, R11 | `EnsureChannel` ; envoi avant l'écriture (comme UC-002) | 422 `OTP_DELIVERY_FAILED` (existant) |
| R12 | `Verify` rejoue (UC-003 R11 : même appareil, même code, 60 s), puis `AddVerifiedPhoneNumber` renvoie `false` | |

## Tables

Aucune table nouvelle. Une colonne est ajoutée et une colonne existante est mise à jour.

| Table | Changement | Nombre (7 max) | Clés, index |
|---|---|---|---|
| `one_time_code_contexts` | + `requested_by_user_id uuid NULL` (`null` = code de connexion) | 6 | FK `users(id)` ON DELETE CASCADE ; index `ix_one_time_code_contexts_requested_by` (exigé par la FK et la suppression UC-011) |
| `users` | `phone_number` (déjà nullable) écrit par `EfUserRepository.Save` sur un compte existant, avec `version` | 5 | `ux_users_phone_number` existant (UNIQUE partiel) |

Migration `OneTimeCodeRequester` : une colonne nullable, un index, une clé étrangère. Elle ne détruit rien.

## Contrat

Les deux routes exigent un utilisateur connecté (`RequireAuthorization`) et l'en-tête `X-CvIa-Request: 1` (middleware CSRF global).

**`POST /api/v1/me/phone-number/code`** : demander le code d'ajout. Limiteur `otp-ip`, en plus des limites du domaine.

- `Request` (`RequestPhoneNumberCodeRequest`) : `countryCode` (`^[A-Z]{2}$`), `nationalNumber` (comme UC-002), `channel` (`sms` | `whatsapp`). Il n'y a ni langue (celle du compte, R9), ni conditions (Q4), ni code parrain.
- Appareil : il est lu dans `cvia_device`, ou créé et posé dans le cookie s'il est absent, comme dans UC-002. Un compte Google n'a souvent pas ce cookie.
- `Response` 200 (`RequestOtpCodeBody`, le corps de UC-002, réutilisé) : `{ channel, expiresInSeconds, resendAfterSeconds }`.
- Erreurs : 400, 401, 403 `CSRF_HEADER_MISSING`, 404 (compte supprimé), 422 (R1 à R3, R10, R11), 429.

**`PUT /api/v1/me/phone-number`** : vérifier le code et ajouter le numéro. Limiteur `auth-ip`.

- `Request` (`AddPhoneNumberRequest`) : `phoneNumber` (E.164, `^\+[1-9][0-9]{6,14}$`) et `code` (`^[0-9]{6}$`).
- `Response` : 204. Le front invalide `ME`, et `GET /me` renvoie alors `phoneNumber`.
- `Idempotency-Key` : non. Le rejeu est couvert par R12.
- Erreurs : 400, 401, 403, 404, 409 (version, ou course sur l'unicité du numéro), 422 (R1, R4 à R7), 429.

Rien ne change sur `GET /me`. Le profil et le rappel de l'accueil (R13) se fondent sur `phoneNumber == null`.

## Crédits

Aucune écriture. `PhoneNumberVerified` permettra à `Billing` d'offrir les 10 crédits, une fois par empreinte de numéro (R8).

## Tâche de fond

Sans objet. Le relais d'outbox livre `PhoneNumberVerified`, qui n'a pas encore d'abonné.

## Ports externes

Les ports de UC-002 et UC-003 (`IOtpSender`, `IIdentityHasher`, `IOneTimeCodeGenerator`) servent tels quels. Si l'envoi tombe en panne : `OTP_DELIVERY_FAILED`, rien n'est gardé (R11).

## Lectures

Aucune nouvelle. `GetMe` est inchangé.

## Événements

| Fait | Type | Qui réagit |
|---|---|---|
| `PhoneNumberVerified` (`identity.phone_number_verified`, existant) : `UserId`, `PhoneNumberFingerprint`, `OccurredAt` | `IIntegrationEvent` (outbox) | personne aujourd'hui ; `Billing` plus tard |

## Pas d'écriture (TDD)

1. `OneTimeCode.Verify` avec `requestedBy` : S7, S8, et un code d'ajout refusé par la connexion (unit).
2. `User.EnsureCanAddPhoneNumber` et `AddVerifiedPhoneNumber` : S1, S4 (événement), rejeu S11 (unit).
3. `RequestPhoneNumberCodeHandler` avec fakes : S1, S2, S3, S10 (langue du compte).
4. `AddPhoneNumberHandler` avec fakes : S4, S5, S6, S9 (refus après le bon code, rien d'écrit), S11.
5. Persistance : colonne `requested_by_user_id` relue ; `Save` d'un compte existant écrit `phone_number` (intégration). Migration relue.
6. E2E HTTP : parcours Google → code → ajout → `GET /me` affiche le numéro → connexion par ce numéro, même compte (S12).
7. Front : feuille « numéro » sur le profil (pays, numéro, canal, puis code) et rappel sur l'accueil (R13).

## Questions techniques

| # | Question | Recommandation | Réponse du user |
|---|---|---|---|
| T1 | `one_time_code_contexts.terms_version` est `NOT NULL`, mais un code d'ajout ne demande aucune acceptation (Q4). Que mettre dans la colonne ? | Écrire la version en vigueur, jamais relue pour un code d'ajout. On évite ainsi de modifier une colonne existante. | Décision du user (2026-12-21) : version en vigueur |
| T2 | Course sur l'unicité du numéro (deux comptes vérifient le même numéro au même instant) : 409 générique, ou `PHONE_NUMBER_TAKEN` comme l'e-mail ? | 409 générique. Traduire `ux_users_phone_number` changerait aussi la réponse de UC-003. Au nouvel essai, R7 répond `PHONE_NUMBER_TAKEN`. | Décision du user (2026-12-21) : 409 générique |
| T3 | `backend-security` est obligatoire sur ce périmètre (OTP, `CLAUDE.md`), et tu as demandé « sans agents ». | Je fais l'audit moi-même à l'étape 6, en suivant la grille de l'agent `backend-security`. | Décision du user (2026-12-21) : audit par la session principale |

## Audit sécurité (2026-12-21)

Fait par la session principale, selon la grille de `backend-security` (décision du user, T3). Résultat : **0 critique, 0 important.**

**Ce qui a été vérifié :**
- **Autorisation** : le compte vient du JWT (`ICurrentUser`), jamais du corps.
- **CSRF** : l'en-tête `X-CvIa-Request` est exigé (E2E 403).
- **Requêtes** : elles sont fermées (`UnmappedMemberHandling`).
- **Énumération** : la demande de code ne consulte aucun autre compte. `PHONE_NUMBER_TAKEN` n'arrive qu'après le bon code, et un mauvais code sur un numéro pris répond `OTP_INVALID`.
- **Usage du code (R6)** :
  - un code d'ajout ne connecte personne, et un code de connexion n'ajoute rien (E2E dans les deux sens) ;
  - le code d'un autre compte est refusé ;
  - ces refus répondent toujours `OTP_EXPIRED` sans rien compter, donc ils ne révèlent rien.
- **Rejeu** : il faut le même appareil, le même code, et moins de 60 s.
- **Données personnelles** :
  - les messages d'erreur sont constants ;
  - le dispatcher ne journalise que le nom de la commande ;
  - `PhoneNumberVerified` ne porte que l'empreinte.
- **Suppression du compte** : la clé étrangère `requested_by_user_id` est en `ON DELETE CASCADE`.

| # | Gravité | Constat | Suite |
|---|---|---|---|
| m1 | mineur, déjà présent avec UC-002 | Un compte connecté peut demander un code d'ajout pour le numéro d'un tiers : SMS non sollicité, plafonné à 5 par heure et par numéro, 10 par appareil, plus le limiteur `otp-ip`. Trois faux codes depuis son propre appareil bloquent ce numéro 15 min, connexion comprise (Q3). Un visiteur anonyme peut déjà faire de même par UC-002 : cette route n'ouvre aucune surface nouvelle. | ouvert ; à revoir avec un limiteur par compte si l'abus apparaît |
| m2 | mineur, déjà présent avec UC-002 | Un code d'ajout remplace le code de connexion en cours du même numéro (seul le dernier code compte) : le titulaire doit redemander un code. Le délai de 60 s entre deux codes limite l'effet. | ouvert |
| m3 | information, pour `Billing` | Le pays du numéro peut différer du pays du compte (Q2). `Billing` ne doit pas déduire la devise ou les moyens de paiement de l'indicatif. | à reprendre avec `Billing` |
