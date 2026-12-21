# UC-008 Ajouter un e-mail, UC-009 Confirmer son e-mail par lien

**Statut** : cadrage rapide écrit par la session principale le 2026-12-21, sans `usecase-writer` (demande du user). Règles par défaut marquées `[DÉFAUT]` : à reconfirmer quand le PRD sera déposé.
**Module** : `Identity`
**Exigence PRD** : `AUTH-02` (écran E20 « Profil »)
**Coût en crédits** : 0.
**Périmètre critique** : oui (route anonyme, jeton de confirmation, donnée personnelle) : `backend-security` obligatoire.

---

# Partie 1 : métier

**UC-008** : en tant qu'utilisateur connecté, je veux ajouter mon e-mail depuis mon profil, pour recevoir mes documents et pouvoir récupérer mon compte.
**UC-009** : en tant que propriétaire de cet e-mail, je veux le confirmer en ouvrant le lien reçu, pour qu'il soit vérifié sur mon compte.

## Règles UC-008 (ajouter)

| # | Règle | Exemple | Source |
|---|---|---|---|
| A1 | Seul un utilisateur connecté ajoute un e-mail, à son propre compte. | Session terminée : refus 401. | UC-007a R1 |
| A2 | L'adresse doit être bien formée (254 caractères au plus). Elle est enregistrée en minuscules, sans espaces autour. | « Awa@Mail.CM » devient « awa@mail.cm » ; « awa@ » : refus. | `[DÉFAUT]` |
| A3 | Un compte qui a déjà un e-mail vérifié ne peut pas en ajouter un autre (le changement d'e-mail est hors périmètre). | Compte Google (e-mail vérifié) : refus `EMAIL_ALREADY_VERIFIED`. | `[DÉFAUT]`, UC-004 R7 |
| A4 | Une adresse déjà **vérifiée** sur un autre compte est refusée, comme à la connexion Google. Une adresse seulement en attente sur un autre compte ne bloque rien. | awa@mail.cm vérifiée sur le compte B : le compte A est refusé (`EMAIL_TAKEN`). | UC-004 R4 ; audit M3 (pas d'accaparement par une adresse non vérifiée) |
| A5 | L'adresse est gardée **non vérifiée** et un lien de confirmation lui est envoyé. Ajouter de nouveau (même adresse ou une autre) remplace l'adresse en attente et rend l'ancien lien inutilisable. | Ajout de awa@mail.cm puis de awa@gmail.com : seul le second lien marche. | `[DÉFAUT]` |
| A6 | Au plus 3 envois de lien par compte et par heure. | 4e ajout dans l'heure : refus 429, avec le délai d'attente. | `[DÉFAUT]` (coût et spam) |
| A7 | L'e-mail de confirmation est rédigé dans la langue du compte. | Compte en anglais : e-mail en anglais. | UC-007a R9 |

## Règles UC-009 (confirmer)

| # | Règle | Exemple | Source |
|---|---|---|---|
| C1 | Le lien marche sans être connecté, sur n'importe quel appareil. | Lien ouvert sur l'ordinateur : l'e-mail est vérifié. | `[DÉFAUT]` |
| C2 | Le lien est valable 24 h et une seule fois. Seul le dernier lien envoyé au compte marche. | Lien de 25 h : refus `EMAIL_LINK_EXPIRED`. Lien déjà utilisé ou remplacé : refus `EMAIL_LINK_INVALID`. | `[DÉFAUT]` |
| C3 | Si l'adresse a été vérifiée sur un autre compte entre-temps, la confirmation est refusée. | B vérifie awa@mail.cm avant que A ouvre son lien : A est refusé (`EMAIL_TAKEN`). | A4 |
| C4 | Une confirmation réussie rend l'adresse vérifiée sur le compte ; le profil l'affiche comme telle. | | `AUTH-02` |

## Hors périmètre

Changer ou retirer un e-mail vérifié ; se connecter par e-mail ; envoyer des documents par e-mail ; lier Google (UC-013).

---

# Partie 2 : conception (`backend-builder`, à la demande du user de ne pas séparer)

**Statut** : conçue et écrite par `backend-builder` le 2026-12-21 sans accord séparé ; `backend-security` à passer.
**Taille** : deux commandes, une migration, un port d'envoi, un limiteur.

## Agrégat et tables

`User` (existant) porte l'e-mail (`UserEmail`, déjà là) et l'**e-mail en attente de confirmation** (`EmailConfirmation` : empreinte du jeton, date d'envoi, date d'échéance).

| Table | Colonnes | Changement |
|---|---|---|
| `user_emails` (3, existante) | `user_id` (PK, FK), `email`, `verified_at` | l'index unique `ux_user_emails_email` est remplacé par `ux_user_emails_verified_email` : UNIQUE sur `email` **`WHERE verified_at IS NOT NULL`** (A4, C3). Une adresse en attente ne bloque personne. |
| `user_email_confirmations` (4, **nouvelle**) | `user_id` (PK, FK `users`, cascade), `token_hash` (`bytea`, UNIQUE), `sent_at`, `expires_at` | une ligne au plus par compte : un nouvel envoi **remplace** la ligne (A5, C2 « seul le dernier lien marche ») ; la confirmation la **supprime** (usage unique). Pas de colonne `status` : l'état « en attente » est la présence de la ligne. |

Migration `UserEmailConfirmations` (non destructive : l'index est recréé en moins strict, aucune donnée ne bouge).

Concurrence : tout changement d'e-mail ou de confirmation incrémente `users.version`, donc une confirmation et un ajout simultanés ne s'écrasent pas (409 `CONCURRENCY_CONFLICT`). Ces commandes ne sont **pas** rejouées automatiquement (un rejeu renverrait l'e-mail).

## Règles → où

| Règle | Où | Refus |
|---|---|---|
| A1 | route authentifiée, `UserId` de `ICurrentUser` | 401 ; 404 `USER_NOT_FOUND` |
| A2 | `Request` (`[Required]`, `[EmailAddress]`, `[MaxLength(254)]`) ; `EmailAddress.Normalize` dans le domaine (espaces, minuscules, forme, 254) | 400 ; 422 `EMAIL_INVALID` (défense du domaine) |
| A3 | `User.RequestEmailConfirmation` | 422 `EMAIL_ALREADY_VERIFIED` |
| A4 | handler : `IUserRepository.EmailIsTaken` (adresses **vérifiées** seulement) | 422 `EMAIL_TAKEN` |
| A5 | `User.RequestEmailConfirmation` remplace l'adresse et la confirmation | |
| A6 | limiteur **par compte** `email-user` : 3 requêtes par heure (`RateLimiting:EmailConfirmationsPerUserPerHour`) | 429 + `Retry-After` |
| A7 | `EmailConfirmationMessage.Language = user.Language` ; textes dans `EmailMessages(.en).resx` | |
| C1 | `POST /auth/email/confirm` anonyme, CSRF exigé, limiteur `auth-ip` | |
| C2 | `User.ConfirmEmail` : échue dès `expires_at` ; jeton inconnu, utilisé ou remplacé = aucune ligne | 422 `EMAIL_LINK_EXPIRED` / `EMAIL_LINK_INVALID` |
| C3 | handler : `EmailIsTaken` ; en course, l'`23505` de l'index partiel devient `EMAIL_TAKEN` (table de correspondance du dispatcher) | 422 `EMAIL_TAKEN` |
| C4 | `verified_at` posé ; `GET /me` ajoute `emailVerified` | |

**A6 : limiteur plutôt que comptage en base.** Un comptage en base exigerait une table d'envois (ou de perdre « remplace la ligne ») pour une borne qui n'est qu'un filet anti-spam. Le limiteur par compte réutilise la mécanique existante (`RateLimitingExtensions`), sans table. Conséquences assumées : il compte les **requêtes** (un refus 422 consomme un jeton) et il est **par instance** (en mémoire) ; à reconsidérer avec Redis si l'API passe à plusieurs instances.

## Jeton

32 octets aléatoires (`RandomNumberGenerator`) en base64url (43 caractères), dans le lien. Seule l'**empreinte HMAC-SHA256** (clé `Identity:Secrets:HashingKey`, préfixe `email|`) est stockée. Validité 24 h (`TimeProvider`). Le jeton n'apparaît ni dans un log, ni dans une `Command`/`Response` imprimée (`ToString` masqué).

## Routes

| Route | Succès | Erreurs |
|---|---|---|
| `PUT /api/v1/me/email` `{ "email" }` | 204 | 400, 401, 403 `CSRF_HEADER_MISSING`, 404 `USER_NOT_FOUND`, 409 `CONCURRENCY_CONFLICT`, 422 `EMAIL_ALREADY_VERIFIED` / `EMAIL_TAKEN`, 429, 503 `EMAIL_DELIVERY_FAILED` |
| `POST /api/v1/auth/email/confirm` `{ "token" }` (anonyme) | 204 | 400, 403 CSRF, 409, 422 `EMAIL_LINK_INVALID` / `EMAIL_LINK_EXPIRED` / `EMAIL_TAKEN`, 429 |
| `GET /api/v1/me` | + `emailVerified: boolean` | |

## Pièces

- Domaine : `EmailAddress` (normalisation), `EmailConfirmation`, `User.RequestEmailConfirmation` / `ConfirmEmail`, `IUserRepository.GetByEmailConfirmation(hash)`, erreurs `EmailInvalid`, `EmailAlreadyVerified`, `EmailTaken`, `EmailLinkInvalid`, `EmailLinkExpired`, `EmailDeliveryFailed`.
- Application : `RequestEmailConfirmation*` et `ConfirmEmail*` (Command, Response, Handler) ; ports `IEmailSender` (+ `EmailConfirmationMessage`), `IEmailConfirmationTokenGenerator`, `IEmailConfirmationLinks`, et `IIdentityHasher.HashEmailToken`.
- Infrastructure : `UserEmailConfirmationRecord` + configuration, `EfUserRepository` (charge et synchronise e-mail et confirmation), `SmtpEmailSender` (MailKit, `SmtpOptions`, résumé commun `SmtpMailer`), `RandomEmailConfirmationTokenGenerator`, `.resx` FR/EN.
- Api : `EmailConfirmationLinks` (`{Frontend:BaseUrl}/email/confirm?token=…`, jamais `Request.Host`), endpoints, requêtes, mappers, politique `email-user`.

## Événements, coût

Aucun événement (aucun abonné). Coût 0.

## Ce que le front doit savoir

Après `PUT /me/email` : afficher l'adresse comme « en attente » (`email` non nul, `emailVerified: false`) et proposer de renvoyer le lien (3 par heure). Le lien ouvre `/email/confirm?token=…` : le front appelle `POST /auth/email/confirm` puis affiche le résultat selon le `code`.
