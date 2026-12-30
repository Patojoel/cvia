# Identity : conception commune de UC-001 à UC-006

**Statut** : conception proposée le 2026-12-20, en attente de l'accord du user
**Module** : `Identity` (et le socle `Shared` : outbox, relais, erreurs)
**Fiches** : UC-001 à UC-006 (`docs/use-cases/`). Chaque fiche a sa partie 2, qui renvoie ici pour ce qui est commun : agrégats, tables, cookies, options, ports, lots de construction et contrat du front.
**Périmètre critique** : oui (authentification, jetons, limites de débit, données personnelles, secrets).

---

## 1. Décisions techniques

| Sujet | Décision | Raison |
|---|---|---|
| Transport des jetons | Accès court (JWT HS256, 15 min) et refresh token opaque (30 jours glissants) en **cookies HttpOnly**. Jamais dans le corps, jamais en `localStorage`. | Un script injecté ne peut pas lire un cookie HttpOnly. |
| Lecture du JWT | `JwtBearerEvents.OnMessageReceived` lit le cookie `cvia_at` si l'en-tête `Authorization` est absent. | L'en-tête reste possible pour les tests et le fichier `.http`. |
| CSRF | `SameSite=Strict` sur les cookies de session, **plus** l'en-tête obligatoire `X-CvIa-Request: 1` sur toute requête `POST`, `PUT`, `PATCH` ou `DELETE` sous `/api` (sinon 403 `CSRF_HEADER_MISSING`). | Strict empêche l'envoi des cookies depuis un autre site. L'en-tête personnalisé déclenche un preflight CORS qu'une autre origine ne passe pas. Il couvre aussi un sous-domaine compromis (même « site ») et les routes sans corps (`refresh`, `logout`), où un contrôle du `Content-Type: application/json` ne sert à rien. L'anti-forgery natif obligerait à faire l'aller-retour d'un jeton, sans rien protéger de plus ici. |
| Origine en développement | Proxy Vite : `/api` → `http://localhost:5180`, `changeOrigin: false`. Le front appelle `/api/v1/...` : même origine, donc ni CORS ni `credentials: "include"`. | Les cookies circulent sans `AllowCredentials`. |
| `Secure` sur `http://localhost` | Chrome et Firefox l'acceptent (localhost est un contexte sécurisé). Safari et une adresse de réseau local (test sur téléphone, `http://192.168.x.x`) le refusent. Option `Identity:Cookies:Secure`, `true` par défaut, que l'on peut passer à `false` hors Production pour tester depuis un téléphone. Le démarrage échoue si elle vaut `false` en Production. | |
| Envoi du code OTP | **Directement, dans la commande**, sous un verrou PostgreSQL par numéro (`pg_advisory_xact_lock`). Si l'envoi échoue, l'adapter lève `OtpDeliveryFailed` et la transaction est annulée : rien n'est compté (UC-002 R11). **Pas d'outbox pour le code** : le code en clair n'est jamais écrit nulle part, seule son empreinte HMAC l'est. | R11 demande que le visiteur sache **tout de suite** si l'envoi a échoué, ce que l'outbox (asynchrone) ne permet pas. Le verrou par numéro garantit qu'un double appui n'envoie qu'un code (UC-002 S14). Risques acceptés : la transaction reste ouverte le temps de l'envoi (5 s au plus) ; si la validation échoue après l'envoi (rare), le visiteur reçoit un code inutilisable et en redemande un. |
| Appareil (UC-002 R7) | Un **identifiant d'appareil** : UUID v7 généré par le backend et posé dans le cookie HttpOnly `cvia_device` (400 jours). Les codes envoyés sont comptés **en base** par appareil. En plus, un limiteur par adresse IP (`Microsoft.AspNetCore.RateLimiting`), plus large, protège contre le SMS pumping. | L'IP seule bloquerait des clients légitimes : au Cameroun, les opérateurs mobiles partagent une même IP entre beaucoup d'abonnés (CGNAT). Le comptage en base respecte R11 (un envoi raté ne compte pas), ce qu'un limiteur en mémoire ne sait pas faire. Le cookie s'efface, d'où le filet par IP. |
| Google | Flux « authorization code » côté serveur, avec **PKCE** et `state` dans un cookie court protégé par Data Protection. Le front ne voit aucun jeton Google. L'`id_token` reçu est validé (signature par JWKS, `iss`, `aud`, `exp`, `email_verified`). **Sans `Google:ClientId` ni `Google:ClientSecret`**, un fake fait le même parcours sans quitter l'application (Development et Test seulement ; refusé au démarrage ailleurs). | Ce flux ne demande ni SDK Google dans le front ni jeton exposé, et le fake est trivial. Le handler natif `AddGoogle()` construit l'URL de retour depuis la requête (`Host`), ce qu'interdit la règle « URL publiques depuis la configuration ». |
| Outbox | Table `outbox_messages` écrite par les repositories, dans la transaction du dispatcher. Le relais est un `BackgroundService` qui **réserve** des lots (`FOR UPDATE SKIP LOCKED` + bail), livre chaque message à ses consommateurs (un consommateur = une transaction + une ligne dans `processed_events`), puis le marque traité. Sans MassTransit ni Hangfire. | C'est natif et sûr avec plusieurs instances. |
| Où tourne le relais | Dans `CvIa.Api` (`AddHostedService`), dans `CvIa.Infrastructure/Shared/Outbox/`. **`CvIa.Worker` n'est pas créé** maintenant. | Il n'y a encore aucun consommateur, et un seul processus à déployer au MVP. `SKIP LOCKED` rend le relais sûr si l'API a plusieurs instances. Le relais passera dans `CvIa.Worker` avec le premier cas d'usage IA, sans changer de code. |
| Bibliothèque SMTP | **MailKit** (licence MIT). | Microsoft déconseille `System.Net.Mail.SmtpClient` pour un nouveau développement et renvoie vers MailKit (note de la documentation de `SmtpClient`). |
| Refus qui laisse une trace | Une erreur métier qui implémente `IRecordedRefusal` fait **valider** la transaction par le dispatcher avant d'être relancée. | Un code faux doit être compté (UC-003 R1, R2) et un rejeu doit terminer la session (UC-005 R4) tout en renvoyant un refus. Sinon, l'exception annulerait l'écriture. |

---

## 2. Agrégats et invariants

### `Country` (donnée de référence, lecture seule dans ces cas d'usage)

- `Code` (ISO 3166-1 alpha-2), `DialCode`, `NationalNumberLength`, `OtpChannels`, `DefaultLanguage`, `IsActive`.
- `PhoneNumber ParsePhoneNumber(string nationalNumber)` : chiffres seuls, longueur égale à `NationalNumberLength`, sinon `PhoneNumberInvalid` (UC-002 R2). Il renvoie le VO `PhoneNumber` (E.164 : `+` + indicatif + numéro national).
- `EnsureAvailable()` : `CountryNotAvailable` si le pays est inactif (UC-002 R1, UC-004 R3).
- `EnsureChannel(OtpChannel)` : `OtpChannelUnavailable` (UC-002 R9).
- Port `ICountryRepository.Find(string code)` (donnée de référence : sans `userId`).

### Value objects

| VO | Règle |
|---|---|
| `PhoneNumber` | E.164, construit seulement par `Country.ParsePhoneNumber` ou `PhoneNumber.FromE164` (relecture). `ToString()` masqué : `+237•••••••78`. |
| `PhoneNumberFingerprint` | 32 octets (HMAC-SHA256 du numéro E.164). Sert à retrouver les codes d'un numéro sans stocker le numéro, et à l'événement `PhoneNumberVerified` (« une fois par numéro » de `Billing`). |
| `UiLanguage` | `fr` ou `en` (UC-001 R1). |
| `OtpChannel` | `sms` ou `whatsapp`. |
| `Consent` | `Consent.Give(termsVersion, currentTermsVersion, at)` : `TermsNotAccepted` si la version est vide ou différente de la version en vigueur (UC-002 R3, UC-004 R2). |
| `OtpPolicy` | record pur, construit depuis les options : durée de validité, délai de renvoi, fenêtre, plafonds par numéro et par appareil, tentatives, blocage, délai de rejeu. |
| `SessionPolicy` | record pur : durée glissante (30 jours), grâce du jeton précédent (60 s). |

### `OneTimeCode` (code OTP, glossaire) et le service `OneTimeCodeIssuance`

- **Service de domaine `OneTimeCodeIssuance.Issue(history, ...)`** : il vérifie les règles qui demandent d'autres instances, dans l'ordre R4 (numéro bloqué), R5 (60 s), R6 (5 par numéro par heure glissante), R7 (10 par appareil par heure glissante), puis crée le code. `history` est chargé **sous le verrou du numéro**. Les bornes : renvoi accepté quand `now - lastSentAt >= 60 s` ; un code compte dans la fenêtre si `sentAt > now - 60 min` ; blocage actif tant que `now < lockedAt + 15 min`.
- **Agrégat `OneTimeCode`** : id, empreinte du numéro, appareil, empreinte du code, `SentAt`, `ExpiresAt`, contexte de la demande (pays, canal, langue, version des conditions), vérifications (intentions et issues).
  - `Verify(candidateHash, deviceId, now, policy)` :
    1. bloqué (3 échecs, et `now < 3e échec + 15 min`) : `PhoneNumberLocked` (R2) ;
    2. déjà utilisé : si `deviceId` est celui de la première utilisation et `now < usedAt + 60 s`, nouvelle vérification **confirmée** (UC-003 R11) ; sinon `OtpNoLongerValid` (R5) ;
    3. `now >= ExpiresAt` : `OtpExpired` (R4) ;
    4. empreinte différente (comparée par `CryptographicOperations.FixedTimeEquals`) : vérification **rejetée** enregistrée, puis `OtpInvalid(remainingAttempts)` ; au 3e rejet, `PhoneNumberLocked(retryAfter = 15 min)`. Les deux sont des `IRecordedRefusal` (R1, R2, R3) ;
    5. sinon : vérification **confirmée** (code utilisé).
  - « Remplacé » (R8, R5) se **déduit** : seul le dernier code envoyé pour le numéro est chargé et vérifié. « Expiré » se déduit de `ExpiresAt`, « épuisé » de 3 rejets.
- Un code est **créé seulement s'il est envoyé** : la ligne n'existe que si l'envoi a réussi dans la même transaction.

### `User` (compte)

- Racine : id, pays, langue d'interface, numéro (facultatif), e-mail (facultatif, vérifié ou non), identifiant Google (facultatif), inscription (version des conditions, date, code parrain facultatif), `Version`.
- **Invariant** : un compte a un numéro **ou** un identifiant Google (au moins l'un des deux).
- `RegisterWithPhone(id, phone, fingerprint, country, language, consent, referralCode, now)` enregistre `UserRegistered` (méthode `phone`) **et** `PhoneNumberVerified` (UC-003 R6, R7, R10).
- `RegisterWithGoogle(id, googleId, email, country, language, consent, referralCode, now)` enregistre `UserRegistered` (méthode `google`) seulement (UC-004 R7, R8, R9).
- Une connexion sans création ne modifie rien et n'enregistre aucun événement (UC-003 R9, R10 ; UC-004 R6).
- Unicités tranchées par la base : numéro (UC-003 R8), identifiant Google (UC-004 R5), e-mail (UC-004 R4).
- Port `IUserRepository` : `FindByPhone(PhoneNumber)`, `FindByGoogleId(string)`, `EmailIsTaken(string)`, `Save(User)`. **Exception documentée** : ces recherches précèdent l'authentification et ne prennent donc pas de `userId`.

### `Session`

- Racine : id, `UserId`, étapes (ouverte, renouvelée, déconnectée, révoquée), jetons de renouvellement (empreinte SHA-256, date d'émission, échéance), `Version`. **Une session est la famille** de ses refresh tokens.
- `Open(id, userId, stateId, tokenHash, now, policy)` : étape `opened` et premier jeton, qui expire à `now + 30 j`.
- `Renew(presentedHash, stateId, newHash, now, policy)` :
  1. session terminée (`logged_out` ou `revoked`) : `SessionEnded` (UC-005 R1) ;
  2. jeton présenté = dernier jeton : si `now >= ExpiresAt`, `SessionExpired` (R2) ; sinon étape `renewed` et nouveau jeton, qui expire à `now + 30 j` (R2, glissant) ;
  3. jeton présenté = **jeton précédent** et dernier jeton émis il y a moins de 60 s : même renouvellement (R5, deux renouvellements simultanés ; R6, réponse perdue puis renvoi aussitôt) ;
  4. tout autre jeton déjà remplacé : étape `revoked`, puis `RefreshTokenReused` (`IRecordedRefusal`, R4).
- `LogOut(stateId, now)` : étape `logged_out` ; sans effet si la session est déjà terminée (UC-006 R5). Possible si la session est expirée.
- Port `ISessionRepository` : `FindByRefreshTokenHash(byte[])` (**exception documentée** : la possession du jeton tient lieu d'identité), `Save(Session)`.

### Erreurs métier

| Code | HTTP | Erreur (`Domain/Identity/Errors`) | Règle |
|---|---|---|---|
| `COUNTRY_NOT_AVAILABLE` | 422 | `CountryNotAvailable` | UC-002 R1, UC-004 R3 |
| `PHONE_NUMBER_INVALID` | 422 | `PhoneNumberInvalid` | UC-002 R2 |
| `OTP_CHANNEL_UNAVAILABLE` | 422 | `OtpChannelUnavailable` | UC-002 R9 |
| `TERMS_NOT_ACCEPTED` | 422 | `TermsNotAccepted` | UC-002 R3, UC-004 R2 |
| `PHONE_NUMBER_LOCKED` + `retryAfterSeconds` | 422 | `PhoneNumberLocked` (enregistré au 3e échec) | UC-002 R4, UC-003 R2 |
| `OTP_RESEND_TOO_EARLY` + `retryAfterSeconds` | 422 | `OtpResendTooEarly` | UC-002 R5 |
| `OTP_TOO_MANY_REQUESTS` + `retryAfterSeconds` | 422 | `OtpTooManyRequests` | UC-002 R6, R7 |
| `OTP_DELIVERY_FAILED` | 503 | `OtpDeliveryFailed : ServiceUnavailableError` | UC-002 R11 |
| `OTP_INVALID` + `remainingAttempts` | 422 | `OtpInvalid` (enregistré) | UC-003 R1, R3 |
| `OTP_EXPIRED` | 422 | `OtpExpired` (aussi quand aucun code n'existe pour ce numéro) | UC-003 R4 |
| `OTP_NO_LONGER_VALID` | 422 | `OtpNoLongerValid` | UC-003 R5, R11 hors délai |
| `EMAIL_ALREADY_USED` | redirection | `EmailAlreadyUsed` | UC-004 R4 |
| `GOOGLE_EMAIL_NOT_VERIFIED` | redirection | `GoogleEmailNotVerified` | UC-004 R1 (voir les questions) |
| `GOOGLE_UNAVAILABLE` | redirection | `GoogleSignInUnavailable : ServiceUnavailableError` | UC-004 R1 |
| `SESSION_INVALID` | 401 | `SessionInvalid : UnauthenticatedError` (cookie absent ou jeton inconnu) | UC-005 |
| `SESSION_EXPIRED` | 401 | `SessionExpired` | UC-005 R2 |
| `SESSION_ENDED` | 401 | `SessionEnded` | UC-005 R1 |
| `SESSION_REVOKED` | 401 | `RefreshTokenReused` (enregistré) | UC-005 R4 |
| `CSRF_HEADER_MISSING` | 403 | middleware `Api/Shared` | §1 |
| `TOO_MANY_REQUESTS` | 429 | limiteur par IP | §1 |

Le texte (`Detail`) est constant, sans numéro ni e-mail. Les valeurs utiles au front passent par des extensions ProblemDetails numériques (`remainingAttempts`, `retryAfterSeconds`).

---

## 3. Tables

Les ids sont des `uuid` v7 générés par `IIdGenerator` (`ValueGeneratedNever`). Toutes les dates sont en `timestamptz`.

| Table | Colonnes (type) | Nb | Clés, unicités, index |
|---|---|---|---|
| `countries` | `code char(2)`, `dial_code text` (`"237"`), `national_number_length smallint`, `otp_channels text[]`, `default_language text`, `is_active boolean` | 6 | PK `code` ; `CHECK (otp_channels <@ ARRAY['sms','whatsapp'] AND cardinality(otp_channels) >= 1)` ; `CHECK (default_language IN ('fr','en'))` |
| `one_time_codes` | `id uuid`, `phone_fingerprint bytea`, `device_id uuid`, `code_hash bytea`, `sent_at timestamptz`, `expires_at timestamptz`, `version int` | 7 | PK `id` ; index `(phone_fingerprint, sent_at DESC)` ; index `(device_id, sent_at)` |
| `one_time_code_contexts` | `one_time_code_id uuid`, `country_code char(2)`, `channel text`, `ui_language text`, `terms_version text` | 5 | PK et FK `one_time_code_id` ; FK `country_code` → `countries` |
| `one_time_code_states` | `id uuid`, `one_time_code_id uuid`, `step text` (`verified`), `requested_at timestamptz`, `device_id uuid` | 5 | PK `id` ; FK `one_time_code_id` ; index `(one_time_code_id)` |
| `one_time_code_completed_steps` | `state_id uuid`, `one_time_code_id uuid`, `step text`, `outcome text` (`confirmed`, `rejected`), `completed_at timestamptz` | 5 | PK et FK `state_id` (une vérification se termine une fois) ; index `(one_time_code_id)` |
| `users` | `id uuid`, `country_code char(2)`, `ui_language text`, `phone_number text` (E.164, nullable), `version int` | 5 | PK `id` ; **UNIQUE partiel** `(phone_number) WHERE phone_number IS NOT NULL` ; FK `country_code` |
| `user_registrations` | `user_id uuid`, `terms_version text`, `terms_accepted_at timestamptz`, `referral_code text` (nullable) | 4 | PK et FK `user_id` |
| `user_emails` | `user_id uuid`, `email text` (minuscules), `verified_at timestamptz` (nullable) | 3 | PK et FK `user_id` ; **UNIQUE** `(email)` |
| `user_google_identities` | `user_id uuid`, `google_id text` (`sub`), `linked_at timestamptz` | 3 | PK et FK `user_id` ; **UNIQUE** `(google_id)` |
| `sessions` | `id uuid`, `user_id uuid`, `version int` | 3 | PK `id` ; UNIQUE `(user_id, id)` ; FK `user_id` |
| `session_states` | `id uuid`, `user_id uuid`, `session_id uuid`, `step text` (`opened`, `renewed`, `logged_out`, `revoked`), `requested_at timestamptz` | 5 | PK `id` ; UNIQUE `(user_id, id)` ; FK `(user_id, session_id)` → `sessions` ; index `(user_id, session_id)` |
| `session_completed_steps` | `state_id uuid`, `user_id uuid`, `session_id uuid`, `step text`, `outcome text`, `completed_at timestamptz` | 6 | PK `state_id` ; FK `(user_id, state_id)` → `session_states` ; FK `(user_id, session_id)` → `sessions` |
| `session_refresh_tokens` | `state_id uuid` (étape qui l'a émis), `user_id uuid`, `session_id uuid`, `token_hash bytea`, `issued_at timestamptz`, `expires_at timestamptz` | 6 | PK `state_id` ; **UNIQUE** `(token_hash)` ; index `(user_id, session_id, issued_at DESC)` ; FK `(user_id, session_id)` |
| `outbox_messages` | `id uuid`, `type text`, `payload jsonb`, `occurred_at timestamptz`, `attempts int`, `next_attempt_at timestamptz`, `processed_at timestamptz` (nullable) | 7 | PK `id` ; index partiel `(next_attempt_at) WHERE processed_at IS NULL` ; index partiel `(processed_at) WHERE processed_at IS NOT NULL` (purge) |
| `processed_events` | `consumer text`, `event_id uuid`, `processed_at timestamptz` | 3 | PK `(consumer, event_id)` |

Remarques :

- **Écart au PRD §9 `Users`** (un seul objet avec téléphone, e-mail, `GoogleId`, pays, langue, consentement) : découpé en 4 tables 1-1 d'un même agrégat, pour tenir dans 7 colonnes et parce que l'e-mail, Google et l'inscription changent séparément.
- **Pas de colonne `status`** : le défi OTP et la session ont leurs `_states` et `_completed_steps`, en `INSERT` seul. Le contexte d'une vérification OTP réussie (l'appareil) va dans `one_time_code_states.device_id`.
- Le **numéro n'est pas stocké en clair** dans les tables OTP (seulement son empreinte HMAC) : un visiteur qui ne s'inscrit jamais ne laisse pas son numéro en base.
- `outbox_messages.payload jsonb` : prévu par le skill `aspnet-stack`. Il entre dans les exceptions de `docs/domains.md`.
- Seed (dans la migration, `HasData`) : `CM` (`237`, 9, `{sms}`, `fr`, **actif**), `CI` (`225`, 10, `{sms}`, `fr`, inactif), `SN` (`221`, 9, `{sms}`, `fr`, inactif), `NG` (`234`, 10, `{sms}`, `en`, inactif), `GH` (`233`, 9, `{sms}`, `en`, inactif). Seul le Cameroun est actif (UC-002 R1), avec le SMS seul (exemple de UC-002 R9). Voir les questions.

---

## 4. Cookies

| Cookie | Contenu | `Path` | `SameSite` | `HttpOnly` / `Secure` | Durée | Posé par | Effacé par |
|---|---|---|---|---|---|---|---|
| `cvia_at` | JWT d'accès (`sub`, `iat`, `exp`, `iss`, `aud`, `typ=at+jwt`) | `/api` | Strict | oui / option | 15 min (= `exp`) | vérification OTP, Google, renouvellement | déconnexion, renouvellement refusé |
| `cvia_rt` | refresh token opaque (32 octets aléatoires, base64url) | `/api/v1/auth/session` | Strict | oui / option | 30 jours, reposé à chaque renouvellement | vérification OTP, Google, renouvellement | déconnexion, renouvellement refusé |
| `cvia_device` | id d'appareil (UUID v7) | `/api/v1` (UC-111 : les codes se demandent aussi sous `/me`) | Strict | oui / option | 400 jours | demande de code réussie, s'il manquait | jamais |
| `cvia_google` | `state`, `code_verifier` PKCE, pays, langue, version des conditions, code parrain, échéance ; **chiffré et signé** par Data Protection | `/api/v1/auth/google` | **Lax** (le retour de Google est une navigation venue d'un autre site) | oui / option | 10 min | `GET /auth/google/start` | `GET /auth/google/callback` |

Aucun préfixe `__Host-` : il impose `Path=/`, incompatible avec le `Path` restreint du refresh token.

---

## 5. Endpoints

| Méthode et route (`/api/v1`) | Accès | Fiche | Succès |
|---|---|---|---|
| `GET /countries` | `AllowAnonymous` (donnée de référence publique) | UC-002 R1 | 200 |
| `POST /auth/otp/request` | `AllowAnonymous` (visiteur), limiteur `otp-ip` | UC-002 | 200 |
| `POST /auth/otp/verify` | `AllowAnonymous` (visiteur), limiteur `auth-ip` | UC-003 | 200 + cookies |
| `GET /auth/google/start` | `AllowAnonymous` (visiteur), limiteur `auth-ip` | UC-004 | 302 vers Google (ou vers le callback, avec le fake) |
| `GET /auth/google/callback` | `AllowAnonymous` (retour de Google, protégé par `state` et PKCE), limiteur `auth-ip` | UC-004 | 302 vers `{Frontend:BaseUrl}/app` + cookies, ou `{Frontend:BaseUrl}/auth?error=<CODE>` |
| `POST /auth/session/refresh` | `AllowAnonymous` (l'accès court est échu par définition ; la preuve est le cookie `cvia_rt`), limiteur `session`, 401 `SESSION_INVALID` sans cookie avant toute commande | UC-005 | 200 + cookies |
| `DELETE /auth/session` | `AllowAnonymous` (doit marcher avec un accès échu, UC-006 R4), limiteur `session` | UC-006 | 204 + cookies effacés quelle que soit l'issue |
| `GET /me` | authentifié | UC-001 R6, UC-003 R9 | 200 |

Le détail (`Request`, `Response`, erreurs) est dans la partie 2 de chaque fiche.

**Exception à « un endpoint = une expression »** (à noter dans `docs/domains.md`) : les endpoints de connexion écrivent des cookies. Ils passent par des fonctions statiques de `Api/Identity/Cookies/SessionCookies.cs` (`SignedIn(response, result, options)`, `Cleared(response)`) qui posent les cookies et renvoient le corps public, sans jeton. La `Response` du handler (avec les jetons en clair) ne sort jamais telle quelle en JSON. Les endpoints Google ajoutent un filtre `RedirectOnDomainErrorFilter`, qui transforme une `DomainError` en redirection `/auth?error=<code>`.

---

## 6. Événements (`IIntegrationEvent`, par l'outbox)

| Fait | `Type` | Contenu | Émis par | Abonnés |
|---|---|---|---|---|
| `UserRegistered` | `identity.user_registered` | `UserId`, `CountryCode`, `UiLanguage`, `SignUpMethod` (`phone` ou `google`), `ReferralCode` (facultatif), `OccurredAt` | `User.RegisterWithPhone`, `User.RegisterWithGoogle` | **aucun pour l'instant** (plus tard : `Referral`) |
| `PhoneNumberVerified` | `identity.phone_number_verified` | `UserId`, `PhoneNumberFingerprint` (base64), `OccurredAt` | `User.RegisterWithPhone` (plus tard UC-012) | **aucun pour l'instant** (plus tard : `Billing`, crédits offerts une fois par empreinte) |

Ni numéro, ni e-mail dans les événements. Sans abonné, le relais marque le message traité tout de suite.

---

## 7. Ports, adapters et fakes

| Port (`Application/Identity/Ports`) | Adapter | Développement | Test | En panne |
|---|---|---|---|---|
| `IOtpSender.Send(OtpMessage, ct)` (`PhoneNumber`, `OtpChannel`, `Code`, `UiLanguage`) | `SmtpOtpSender` (MailKit) : e-mail à `<E164>@sms.cvia.local`, sujet `[SMS] CV IA` ou `[WhatsApp] CV IA`, texte tiré de `Infrastructure/Identity/Resources/OtpMessages.resx` (+ `.en.resx`) | Mailpit (`localhost:1026`, interface `http://localhost:8026`) | `RecordingOtpSender` (garde les messages, peut échouer à la demande) | délai de 10 s, puis `OtpDeliveryFailed` (503) et annulation de la transaction. **En Production, le démarrage échoue** tant qu'aucun fournisseur réel n'existe (`Identity:Otp:Sender = Smtp` refusé) |
| `IOneTimeCodeGenerator.Generate()` | `RandomOneTimeCodeGenerator` (`RandomNumberGenerator.GetInt32(0, 1_000_000)`, sur 6 chiffres) | idem | `FixedOneTimeCodeGenerator` | sans objet |
| `IIdentityHasher` : `Fingerprint(PhoneNumber)`, `HashCode(PhoneNumberFingerprint, string code)` | `HmacIdentityHasher` (HMAC-SHA256, clé `Identity:Secrets:HashingKey`, entrées préfixées `phone|` et `otp|`) | idem | l'adapter réel, clé de test | sans objet |
| `IRefreshTokenGenerator` : `New()` → (valeur, empreinte), `Hash(valeur)` | `RandomRefreshTokenGenerator` (32 octets, SHA-256) | idem | l'adapter réel | sans objet |
| `IAccessTokenIssuer.Issue(userId, now)` → (jeton, échéance) | `JwtAccessTokenIssuer` (`Microsoft.IdentityModel.JsonWebTokens`, options `Jwt`, déplacées dans `Infrastructure/Identity/Tokens`) | idem | l'adapter réel | sans objet |
| `IGoogleIdentityProvider` : `AuthorizationUrl(state, codeChallenge)`, `ExchangeCode(code, codeVerifier, ct)` → `GoogleIdentity(GoogleId, Email, EmailVerified)` | `GoogleOAuthIdentityProvider` (client HTTP typé, `AddStandardResilienceHandler` **sans nouvel essai sur POST** : un code Google ne sert qu'une fois ; `id_token` validé par la JWKS de Google via `ConfigurationManager<OpenIdConnectConfiguration>`) | `FakeGoogleIdentityProvider` si `Google:ClientId` ou `Google:ClientSecret` manque : l'URL d'autorisation est `{Google:RedirectUri}?code=fake&state=<state>`, et l'identité est fixe (`fake-google-demo`, `demo.google@cvia.local`, vérifiée) | `ConfigurableGoogleIdentityProvider` (identité choisie par le test) | `GoogleSignInUnavailable` → redirection `GOOGLE_UNAVAILABLE` |

**Nouveaux paquets** (Central Package Management), tous sous licence MIT : `MailKit`, `Microsoft.IdentityModel.JsonWebTokens`, `Microsoft.IdentityModel.Protocols.OpenIdConnect`, `Microsoft.Extensions.Http.Resilience`. Data Protection et le rate limiting sont inclus dans ASP.NET Core.

---

## 8. Options de configuration

Toutes sont validées au démarrage (`ValidateDataAnnotations().ValidateOnStart()` + `Validate(...)` pour les règles par environnement).

### Secrets (`dotnet user-secrets` en local, coffre ailleurs)

| Clé | Rôle | Valeur locale |
|---|---|---|
| `ConnectionStrings:CvIa` | existe déjà | |
| `Jwt:SigningKey` | existe déjà | |
| `Identity:Secrets:HashingKey` | **nouveau**. Clé HMAC des empreintes (numéro, code OTP), en base64, 32 octets au moins. **Ne change jamais** sans plan de migration (voir les questions). | `openssl rand -base64 32` |
| `Google:ClientSecret` | facultatif ; absent → fake (Development et Test) | |
| `Smtp:Password` | facultatif (Mailpit n'en demande pas) | |

### Non secrets (`appsettings.json`, `appsettings.Development.json`)

| Clé | Défaut | Development | Remarque |
|---|---|---|---|
| `Jwt:AccessTokenMinutes` | 15 | 15 | UC-005 R3 |
| `Identity:Otp:CodeLifetimeSeconds` | 300 | 300 | UC-002 R8 |
| `Identity:Otp:ResendDelaySeconds` | 60 | 60 | UC-002 R5 |
| `Identity:Otp:WindowMinutes` | 60 | 60 | UC-002 R6, R7 |
| `Identity:Otp:MaxCodesPerNumberAndDevice` | 5 | 5 | UC-002 R6 : par couple (numéro, appareil) |
| `Identity:Otp:MaxCodesPerNumber` | 10 | 10 | UC-002 R6 : plafond global du numéro (≥ le précédent) |
| `Identity:Otp:MaxCodesPerDevice` | 10 | 10 | UC-002 R7 |
| `Identity:Otp:MaxAttempts` | 3 | 3 | UC-003 R1, R2 |
| `Identity:Otp:LockoutMinutes` | 15 | 15 | UC-002 R4, UC-003 R2 |
| `Identity:Otp:VerificationReplaySeconds` | 60 | 60 | UC-003 R11 |
| `Identity:Otp:Sender` | (requis) | `Smtp` | `Smtp` accepté en Development et Test seulement (Staging compris refusé) ; `LockoutMinutes*60` doit dépasser `CodeLifetimeSeconds` |
| `Identity:Session:LifetimeDays` | 30 | 30 | UC-005 R2 |
| `Identity:Session:PreviousTokenGraceSeconds` | 60 | 60 | UC-005 R5, R6 |
| `Identity:Consent:TermsVersion` | (requis) | `2026-12-20` | version des conditions en vigueur |
| `Identity:Cookies:Secure` | `true` | `false` (test sur http) | `false` accepté en Development et Test seulement |
| `Smtp:Host` / `Smtp:Port` / `Smtp:UseTls` / `Smtp:From` / `Smtp:Username` | | `localhost` / `1026` / `false` / `CV IA <no-reply@cvia.local>` / vide | |
| `Google:ClientId` | vide | vide (fake) | avec `Google:ClientSecret` : vrai Google |
| `Google:RedirectUri` | (requis) | `http://localhost:5173/api/v1/auth/google/callback` | doit être déclarée telle quelle dans la console Google |
| `Frontend:BaseUrl` | (requis) | `http://localhost:5173` | `https://` exigé en Production ; jamais lue dans la requête |
| `Outbox:PollIntervalSeconds` / `BatchSize` / `MaxAttempts` / `LeaseSeconds` / `RetentionDays` | 2 / 20 / 10 / 60 / 7 | idem | relais |
| `ReverseProxy:KnownProxies` / `ReverseProxy:KnownNetworks` | vides | vides | proxys dont `X-Forwarded-For` est cru (adresses, CIDR). Vides : l'en-tête est ignoré. Le limiteur compte le /64 en IPv6 |
| `RateLimiting:OtpRequestsPerIpPerHour` | 30 | 30 | filet anti-SMS pumping |
| `RateLimiting:AuthRequestsPerIpPerMinute` | 30 | 30 | vérification du code, Google (plus le renouvellement : audit I1) |
| `RateLimiting:SessionRequestsPerTokenPerMinute` | 10 | 10 | renouvellement et déconnexion, par jeton `cvia_rt` (empreinte SHA-256) |
| `RateLimiting:SessionRequestsPerIpPerMinute` | 300 | 300 | renouvellement et déconnexion, filet par IP (IPv6 en /64) ; couvre les appels sans cookie ou à cookie changeant |

`CvIaApiFactory` (tests) fournit `Identity:Secrets:HashingKey`, `Identity:Otp:Sender=Smtp`, `Identity:Consent:TermsVersion` et `Frontend:BaseUrl`, et remplace `IOtpSender` et `IGoogleIdentityProvider` par leurs fakes.

---

## 9. Changements du socle (`Shared`)

1. `IDomainEvent` gagne `DateTimeOffset OccurredAt { get; }` (skill `ddd`).
2. `DomainError` gagne `IReadOnlyDictionary<string, object> Details` (vide par défaut) ; `DomainExceptionHandler` le recopie dans les extensions ProblemDetails.
3. Nouvelles bases dans `Domain/Shared/Errors` : `UnauthenticatedError` (401) et `ServiceUnavailableError` (503, que réutiliseront le paiement et l'IA). Nouveau marqueur `IRecordedRefusal`.
4. `TransactionalCommandDispatcher` : (a) `DbUpdateException` avec `PostgresException { SqlState: "23505" }` → `UniqueConstraintConflict : ConflictError` (code `ALREADY_EXISTS`), point reporté de l'audit UC-000 ; (b) une `DomainError` qui implémente `IRecordedRefusal` → `SaveChanges`, `Commit`, puis relance.
5. Outbox (`Infrastructure/Shared/Outbox/`) : `OutboxMessageRecord` et `ProcessedEventRecord` (+ configurations), `OutboxWriter.Add(IEnumerable<IDomainEvent>)` (appelé par chaque `Save` de repository ; un `IDomainEvent` qui n'est pas d'intégration lève une erreur tant qu'aucun abonné synchrone n'existe), `IntegrationEventTypes` (registre explicite `Type` → type CLR), `OutboxRelay : BackgroundService`, `OutboxOptions`.
6. `Application/Shared/IIntegrationEventConsumer<TEvent>` : `string Name` (stable, clé de `processed_events`) et `Task Handle(TEvent, CancellationToken)`, qui passe par `ICommandDispatcher`.
7. Relais : (1) réservation, dans une transaction courte : `UPDATE outbox_messages SET attempts = attempts + 1, next_attempt_at = now + bail WHERE id IN (SELECT id … WHERE processed_at IS NULL AND attempts < max AND next_attempt_at <= now ORDER BY occurred_at LIMIT n FOR UPDATE SKIP LOCKED) RETURNING …` (SQL paramétré, non composé) ; (2) pour chaque consommateur absent de `processed_events` : transaction (stratégie d'exécution), `Handle` (la commande imbriquée rejoint la transaction), insertion dans `processed_events`, `SaveChanges`, `Commit` ; (3) tous livrés : `processed_at = now` ; sinon `next_attempt_at = now + min(2^attempts s, 5 min)` et journal d'erreur (type et id, jamais le contenu) ; (4) aucun consommateur : traité tout de suite ; (5) une fois par heure, suppression des messages traités depuis plus de `RetentionDays`.
8. `Api/Shared/Csrf/CsrfHeaderMiddleware` (403 `CSRF_HEADER_MISSING`) et `Api/Shared/RateLimiting/RateLimitingExtensions` (politiques `otp-ip` et `auth-ip`, fenêtre glissante par `RemoteIpAddress` ; politique `session` : par empreinte SHA-256 du cookie `cvia_rt` quand il est présent, sans compteur propre sans cookie, plus un filet par IP en limiteur global limité aux routes `session`, rejet en ProblemDetails 429 `TOO_MANY_REQUESTS` + `Retry-After`). `UseRateLimiter()` après `UseAuthorization()`. Le point reporté « `UseForwardedHeaders` avant le déploiement » reste valable : sans lui, le limiteur voit l'IP du proxy.
9. `AuthenticationExtensions` : `OnMessageReceived` lit `cvia_at`. CORS inchangé (liste blanche, sans `AllowCredentials`), puisque le front passe par la même origine.

---

## 10. Lectures (pour `query-perf`)

| Query | Tables | Moyen | Index attendu |
|---|---|---|---|
| `ListActiveCountries` (`GET /countries`) | `countries` | LINQ `AsNoTracking`, `Where(IsActive)`, tri par `code` | PK (5 lignes) |
| `GetMe` (`GET /me`) | `users`, `user_emails`, `user_google_identities` | SQL pur, `WHERE u.id = {userId}`, deux `LEFT JOIN` | PK et PK |

Lectures **côté écriture** (repositories, sous verrou), à vérifier aussi par `EXPLAIN` : derniers codes d'une empreinte (`phone_fingerprint, sent_at DESC`), codes d'un appareil sur l'heure (`device_id, sent_at`), session par empreinte de jeton (`token_hash` UNIQUE), deux derniers jetons d'une session (`user_id, session_id, issued_at DESC`).

---

## 11. Plan de construction (lots pour `backend-builder`)

Un lot = un livrable testé (unit + intégration + E2E du lot), une migration relue, `docs/migrations-history.md` à jour. Mode **light** : tests du lot, puis suite complète avant le commit final ; `backend-security` après les lots 3, 4 et 5 au moins (périmètre critique).

| Lot | Contenu | Périmètre de fichiers | Migration |
|---|---|---|---|
| **1. Socle événements, pays, envoi** | §9 en entier (événements, erreurs, dispatcher, outbox et relais, CSRF, limiteurs) ; table `countries` + seed + `GET /countries` ; `IOtpSender` + `SmtpOtpSender` (Mailpit) + textes `.resx` + garde Production | `Domain/Shared/**`, `Application/Shared/IIntegrationEventConsumer.cs`, `Infrastructure/Shared/**`, `Infrastructure/Identity/Persistence/Country*`, `Infrastructure/Identity/Readers/EfListActiveCountriesReader.cs`, `Infrastructure/Identity/Providers/SmtpOtpSender.cs`, `Infrastructure/Identity/Resources/OtpMessages*.resx`, `Application/Identity/Queries/ListActiveCountries/**`, `Application/Identity/Ports/IOtpSender.cs`, `Api/Shared/**`, `Api/Identity/IdentityEndpoints.cs`, `Program.cs`, `DependencyInjection.cs`, `Directory.Packages.props`, tests associés | `OutboxAndCountries` |
| **2. UC-002 Demander un code** | `Country` (domaine), VO, `OtpPolicy`, `OneTimeCode`, `OneTimeCodeIssuance`, `RequestOtpCode` (commande), 4 tables OTP, cookie `cvia_device`, limiteur `otp-ip` branché, ports générateur et hasher | `Domain/Identity/**`, `Application/Identity/Commands/RequestOtpCode/**`, `Application/Identity/Ports/*`, `Infrastructure/Identity/**`, `Api/Identity/**` | `OneTimeCodes` |
| **3. UC-003 Se connecter par code** (+ ouverture de session et `GET /me`) | `User`, `Session.Open`, `SignInWithOtp`, `GetMe`, 4 tables `user*` + 4 tables `session*`, cookies `cvia_at` et `cvia_rt`, lecture du JWT depuis le cookie, `IAccessTokenIssuer`, `IRefreshTokenGenerator`, événements `UserRegistered` et `PhoneNumberVerified` dans l'outbox | idem + `Application/Identity/Queries/GetMe/**`, `Api/Identity/Cookies/**`, `Api/Shared/Authentication/**` | `UsersAndSessions` |
| **4. UC-005 Rester connecté + UC-006 Se déconnecter** | `Session.Renew`, `Session.LogOut`, `RenewSession`, `LogOut` | `Domain/Identity/Sessions/**`, `Application/Identity/Commands/{RenewSession,LogOut}/**`, `Api/Identity/**` | aucune |
| **5. UC-004 Se connecter avec Google** | `User.RegisterWithGoogle`, `SignInWithGoogle`, `IGoogleIdentityProvider` + adapter réel + fake, cookie `cvia_google` (Data Protection), `RedirectOnDomainErrorFilter`, options `Google` et `Frontend` | `Application/Identity/Commands/SignInWithGoogle/**`, `Infrastructure/Identity/Providers/Google*`, `Api/Identity/Google/**` | aucune |

UC-001 n'a pas de lot backend : il est entièrement dans le front (voir sa fiche).

---

## 12. Contrat pour le front

- **Base** : `VITE_API_BASE_URL=/api/v1` (`.env.example` à modifier) et un proxy Vite `server.proxy: { "/api": { target: "http://localhost:5180", changeOrigin: false } }`. Tout passe par la même origine.
- **Cookies** : le front ne les lit ni ne les écrit jamais. `fetch` garde `credentials: "same-origin"` (la valeur par défaut).
- **En-tête** : `HttpProvider` ajoute `X-CvIa-Request: 1` à toute requête `POST`, `PUT`, `PATCH` ou `DELETE`.
- **Savoir si l'on est connecté** : au lancement, `GET /me`. 200 : connecté (UC-001 R6, accueil). 401 : `POST /auth/session/refresh`, puis, sur 200, `GET /me` de nouveau ; sur 401, non connecté (bienvenue ou connexion selon le drapeau local de UC-001).
- **401 sur n'importe quelle requête** (hors `/auth/*`) : un seul renouvellement à la fois, partagé entre les onglets (`navigator.locks.request("cvia-refresh", …)`), puis on rejoue la requête. 409 sur le renouvellement : on le relance une fois. 401 sur le renouvellement : écran de connexion, brouillons gardés (UC-005).
- **Renouvellement anticipé** : la réponse donne `accessTokenExpiresAt` ; le front peut renouveler une minute avant.
- **Déconnexion hors ligne** (UC-006 R4) : le front efface tout de suite ses données locales (sauf la langue), garde un drapeau « déconnexion à envoyer » et envoie `DELETE /auth/session` au retour du réseau, avant toute autre requête, y compris après un redémarrage de l'application.
- **Google** : `window.location.assign("/api/v1/auth/google/start?country=CM&language=fr&termsVersion=…&referralCode=…")`. Retour sur `/app` (connecté) ou `/auth?error=<CODE>`. Le front ne traduit que les codes connus (§2), sinon il affiche `errors.unknown`.
- **Pays** : `GET /countries` remplace `PREVIEW_COUNTRIES`. Le nom du pays s'affiche avec `Intl.DisplayNames([locale], { type: "region" })` à partir de `code` : aucun nom en base, aucun texte en dur.
- **Types** : `npm run api:types` après chaque lot.

| Route | Corps envoyé | Réponse 2xx |
|---|---|---|
| `GET /countries` | | `[{ "code": "CM", "dialCode": "+237", "nationalNumberLength": 9, "otpChannels": ["sms"], "defaultLanguage": "fr" }]` |
| `POST /auth/otp/request` | `{ "countryCode": "CM", "nationalNumber": "612345678", "channel": "sms", "uiLanguage": "fr", "termsVersion": "2026-12-20" }` | `{ "channel": "sms", "expiresInSeconds": 300, "resendAfterSeconds": 60 }` |
| `POST /auth/otp/verify` | `{ "phoneNumber": "+237612345678", "code": "123456", "referralCode": "AWA123" }` (`referralCode` facultatif) | `{ "userId": "…", "uiLanguage": "fr", "accessTokenExpiresAt": "2026-12-20T10:15:00Z" }` |
| `POST /auth/session/refresh` | aucun | `{ "accessTokenExpiresAt": "…" }` |
| `DELETE /auth/session` | aucun | 204 |
| `GET /me` | | `{ "id": "…", "countryCode": "CM", "uiLanguage": "fr", "phoneNumber": "+237612345678", "email": null, "hasGoogleSignIn": false }` |

Erreurs : ProblemDetails `{ status, detail, code, remainingAttempts?, retryAfterSeconds?, errors? }` (§2).

---

## 13. Tests et seed

| Niveau | Ce qui est prouvé |
|---|---|
| Unit (`CvIa.UnitTests/Identity/`) | chaque règle et chaque borne : 59 s / 60 s, 5e / 6e code, fenêtre glissante à 11 h 00 min 00 s, 10 h 14 min 59 s / 10 h 15 min 00 s, 4 min 59 s / 5 min, 3e échec, rejeu à 40 s / 61 s par le même appareil et par un autre, 30 jours moins une minute / 30 jours, grâce du jeton précédent, rejeu au-delà, déconnexion répétée ; événements émis seulement à la création ; `Country.ParsePhoneNumber`, `Consent` |
| Intégration (`CvIa.IntegrationTests/Persistence/`) | migrations ; unicités (numéro, `google_id`, e-mail, `token_hash`) → `ConflictError` ; le verrou par numéro sérialise deux demandes simultanées (un seul code) et deux vérifications (un seul compte) ; relais : `SKIP LOCKED` avec deux relais, nouvel essai et délai, message sans consommateur traité, consommateur de test idempotent (`processed_events`), purge ; `SmtpOtpSender` contre un conteneur Mailpit (lecture du message par l'API de Mailpit) |
| E2E (`CvIa.IntegrationTests/Http/`, client en `https://localhost` pour que les cookies `Secure` circulent) | parcours complet code → cookies → `GET /me` → renouvellement → déconnexion ; réponses identiques pour un numéro connu ou inconnu (UC-002 R10) ; envoi en échec → 503 sans délai de 60 s ; en-tête CSRF absent → 403 ; rejeu d'un refresh → 401 puis session terminée ; Google (fake) start → callback → `/app` ; e-mail déjà pris → `/auth?error=EMAIL_ALREADY_USED` ; `GET /countries` anonyme ; démarrage refusé en Production sans fournisseur SMS ni Google |
| Architecture | 7 colonnes au plus, aucune colonne `status`, clés non générées ; domaine pur |

**Seed** : les 5 pays (dans la migration). Pas d'utilisateur de démo en base : en Development, la connexion Google factice crée et reconnecte toujours le même compte de démo (`demo.google@cvia.local`), et les codes OTP s'affichent dans Mailpit.

---

## 14. Exceptions aux règles (validées par le user le 2026-12-21)

| Règle | Exception | Raison |
|---|---|---|
| Une transaction = un agrégat | `SignInWithOtp` modifie `OneTimeCode`, `User` (création) et `Session` ; `SignInWithGoogle` modifie `User` et `Session` | Utiliser le code, créer le compte et ouvrir la session doivent réussir ou échouer ensemble : sinon, un code serait consommé sans session ou un compte créé sans connexion (UC-003 R8, R11). |
| Toute méthode de repository prend le `userId` | `IUserRepository.FindByPhone`, `FindByGoogleId`, `EmailIsTaken` ; `ISessionRepository.FindByRefreshTokenHash` ; `IOneTimeCodeRepository` (pas encore de compte) | Ces recherches ont lieu **avant** l'authentification : la preuve est le code, Google ou le refresh token. |
| Un endpoint = une expression | endpoints qui posent des cookies ou redirigent (§5) | Les jetons ne doivent jamais sortir dans le corps. |
| `jsonb` limité à trois usages | `outbox_messages.payload` | Prévu par le skill `aspnet-stack`. |

---

## 15. Questions techniques

| # | Question | Recommandation | Bloquant ? | Réponse du user |
|---|---|---|---|---|
| Q1 | Acceptes-tu les exceptions du §14 ? | Oui. | **oui** (lot 3) | Oui, les 4 exceptions acceptées (user, 2026-12-21). |
| Q2 | Quelle est la version des conditions en vigueur, et comment le front la connaît-il ? | Option `Identity:Consent:TermsVersion` (ex. `2026-12-20`) et la même constante dans le front, à côté des textes. Une version différente est refusée (`TERMS_NOT_ACCEPTED`) et le front fait accepter les nouveaux textes. | **oui** (lot 2) | Version `2026-12-20` ; **case à cocher obligatoire** sur l'écran E02 avant l'envoi du code et avant Google (user, 2026-12-21). |
| Q3 | Seed des pays : seul le Cameroun est actif, avec le SMS seul (UC-002 R1 et exemple de R9). Faut-il activer les autres pays, ou WhatsApp, en Development pour tester le choix du canal ? | Garder ce seed partout, et activer à la main en base locale pour tester. | non | Recommandation retenue par défaut (2026-12-21). |
| Q4 | Google renvoie `email_verified = false` (compte Google créé avec une adresse non Gmail jamais vérifiée) : on refuse ? | Refuser (`GOOGLE_EMAIL_NOT_VERIFIED`) : UC-004 R7 considère l'e-mail comme vérifié, ce qui n'est vrai que si Google le confirme. | non | Recommandation retenue par défaut (2026-12-21). |
| Q5 | Un ancien code (remplacé) saisi : compte-t-il comme une tentative ? | Oui, comme un code faux (`OTP_INVALID`) : seul le dernier code est comparé. L'écran ne distingue donc pas « remplacé » de « faux ». | non | Recommandation retenue par défaut (2026-12-21). |
| Q6 | Pays désactivé entre la demande du code et sa vérification : crée-t-on le compte ? | Oui : la partie 1 ne demande pas de nouveau contrôle, et la fenêtre est de 5 minutes. | non | Recommandation retenue par défaut (2026-12-21). |
| Q7 | Seuils du limiteur par IP (30 demandes de code par heure, 30 appels d'authentification par minute) | Les garder, et les revoir avec les mesures de la bêta (CGNAT). | non | Recommandation retenue par défaut (2026-12-21). |
| Q8 | Durée de conservation des codes OTP (empreintes, appareils) et des messages d'outbox traités | Supprimer les codes de plus de 24 h et les messages traités depuis 7 jours. La purge des codes est un cas d'usage système à ajouter au backlog. | non | Recommandation retenue par défaut (2026-12-21). |
| Q9 | La grâce de 60 s du jeton précédent : une réponse de renouvellement perdue puis renvoyée plus de 60 s après déconnecte l'utilisateur (la sécurité de R4 l'emporte). | Accepter. | non | Recommandation retenue par défaut (2026-12-21). |
| Q10 | En production, front et API sur la même origine (reverse proxy `/api`) ? | Oui : ni CORS avec `credentials`, ni `SameSite=None`. Sinon, il faudra revoir `SameSite` et CORS. | non | Recommandation retenue par défaut (2026-12-21). |
| Q11 | Une seule clé HMAC pour les empreintes : si elle change, `Billing` ne reconnaîtra plus un numéro déjà crédité. | Une clé stable, sauvegardée dans le coffre et jamais changée sans plan de migration. | non | Recommandation retenue par défaut (2026-12-21). |
| Q12 | Après une déconnexion ou une révocation, l'accès court reste valable 15 minutes au plus (JWT sans état). | Accepter au MVP : le cookie est effacé, et le jeton n'est plus renouvelable. | non | Recommandation retenue par défaut (2026-12-21). |
| Q13 | Code parrain mal formé (plus de 32 caractères ou caractères spéciaux) : la validation renvoie 400, ce qui bloquerait l'inscription (UC-003 R7). | Le front écarte un code mal formé avant de le retenir (`^[A-Za-z0-9]{1,32}$`) ; le backend garde cette validation contre les requêtes forgées. | non | Recommandation retenue par défaut (2026-12-21). |
| Q14 | Les clés Data Protection (cookie Google) sont perdues au redémarrage d'un conteneur sans stockage persistant : la connexion Google en cours échoue (`GOOGLE_STATE_INVALID`) et le visiteur recommence. | Accepter au MVP ; persister les clés au premier déploiement (à ajouter aux points reportés du backlog). | non | Recommandation retenue par défaut (2026-12-21). |
