# Modules backend

| Module | Rôle | Commandes | Queries | Statut |
|---|---|---|---|---|
| Identity | comptes, OTP, JWT, Google, profil | existantes : `RequestOtpCode` (UC-002, lot 2), `SignInWithOtp` (UC-003, lot 3), `RenewSession` (UC-005, lot 4), `LogOut` (UC-006, lot 4) ; `SignInWithGoogle` (UC-004, lot 5), `ChangeUiLanguage` (UC-007a : `PUT /me/ui-language`, 204, rejouée une fois sur conflit de version, aucune migration, aucun événement), `RequestEmailConfirmation` (UC-008 : `PUT /me/email`, 204, limiteur `email-user` 3 par heure et par compte, lien par e-mail dans la langue du compte, jeton HMAC 24 h, migration `UserEmailConfirmations`, aucun événement), `ConfirmEmail` (UC-009 : `POST /auth/email/confirm`, anonyme, 204, `EMAIL_LINK_INVALID` / `EMAIL_LINK_EXPIRED` / `EMAIL_TAKEN`), `RequestPhoneNumberCode` (UC-012 : `POST /me/phone-number/code`, 200, code d'ajout lié au compte, message dans la langue du compte, limiteur `otp-ip`), `AddPhoneNumber` (UC-012 : `PUT /me/phone-number`, 204, `PHONE_NUMBER_ALREADY_SET` / `PHONE_NUMBER_TAKEN` après le bon code, `PhoneNumberVerified`, migration `OneTimeCodeRequester`) | existantes : `ListActiveCountries` (lot 1), `GetMe` (UC-003, lot 3 ; `emailVerified` ajouté par UC-008) | conçu (2026-12-20), validé par le user (2026-12-21) ; lots 1 à 5 écrits (outbox, relais, CSRF, limiteurs, `countries`, `IOtpSender`, `RequestOtpCode`, `SignInWithOtp`, `GetMe`, `User`, `Session.Open`, `Session.Renew` (rotation, grâce de 60 s du jeton précédent, rejeu qui révoque la famille), `Session.LogOut` (idempotente), `Session.Restore`, `ISessionRepository.FindByRefreshTokenHash`, `POST /auth/session/refresh`, `DELETE /auth/session`, `User.RegisterWithGoogle`, `IUserRepository.FindByGoogleId` et `EmailIsTaken`, `User.ChangeUiLanguage` et `IUserRepository.Get` (UC-007a), `IGoogleIdentityProvider` (adapter réel `GoogleOAuthIdentityProvider`, fake `FakeGoogleIdentityProvider` en Development et Test sans identifiants), `GET /auth/google/start` et `/callback` (302), cookie `cvia_google` (Data Protection, Lax), `RedirectOnDomainErrorFilter`, options `Google` et `Frontend`, cookies `cvia_at`/`cvia_rt`, cookie `cvia_device` signé) ; voir `docs/use-cases/UC-001-006-identity-conception-commune.md` |
| Cv | CV global, CV adaptés, versions, lettres | aucune | aucune | à faire |
| JobOffers | lecture et extraction des offres, cache | aucune | aucune | à faire |
| Ai | port IA, prompts versionnés, tâches IA, coûts | aucune | aucune | à faire |
| Billing | crédits, packs, paiements, webhooks | existantes : `GrantWelcomeBonus` (UC-020 : envoyée par le consommateur `WhenPhoneNumberVerified` (`billing.grant_welcome_bonus`) de `identity.phone_number_verified`, aucune route ; une fois par empreinte de numéro, montant réglé par pays dans `billing_countries`, échéance 90 jours ; migration `BillingCredits`) | existantes : `GetMyCredits` (UC-021 : `GET /me/credits`, solde et 50 derniers mouvements, deux lectures LINQ d'une table) ; `GetMyCreditPacks` (UC-022 : `GET /me/credit-packs`, packs du pays du compte triés par position et devise ; le pays se lit par la query `GetMeQuery` d'`Identity`, deux lectures LINQ d'une table) | UC-020, UC-021 et UC-022 terminés (2026-12-21) ; agrégat `CreditAccount` (solde en cache `credit_balances`, grand livre `credit_entries` en insertion seule), registre `welcome_bonus_grants`, réglages `billing_countries` (montant de bienvenue, devise ISO 4217), packs `credit_packs` (données de référence par pays, sans `user_id`) |
| Documents | modèles, PDF | aucune | aucune | à faire |
| Referral | parrainage | aucune | aucune | à faire |
| Admin | pays, packs, moyens de paiement, prompts, tableau des coûts | aucune | aucune | à faire |

Le **module modèle** est le premier module complet ; il sera nommé ici.

## Exceptions aux règles des tables

Chaque exception est acceptée par le user, datée, et ajoutée à la liste blanche de `DatabaseModelRules`.

| Table | Règle | Raison | Accord |
|---|---|---|---|
| `outbox_messages` | `jsonb` hors des trois usages permis (`payload`) | l'événement sérialisé ; prévu par le skill `aspnet-stack` | validée par le user (2026-12-21) |

## Autres exceptions (validées par le user le 2026-12-21)

| Où | Règle | Exception | Raison |
|---|---|---|---|
| `SignInWithOtp`, `SignInWithGoogle` | une transaction = un agrégat | `OneTimeCode` + `User` + `Session` (OTP), `User` + `Session` (Google) | utiliser le code, créer le compte et ouvrir la session réussissent ou échouent ensemble (UC-003 R8, R11) |
| `IUserRepository`, `ISessionRepository`, `IOneTimeCodeRepository` | toute méthode prend le `userId` | recherche par numéro, identifiant Google, e-mail, empreinte de refresh token ou de numéro | ces recherches précèdent l'authentification |
| endpoints de connexion (`Api/Identity`) | un endpoint = une expression | ils posent ou effacent des cookies (`SessionCookies`) et, pour Google, redirigent sur erreur (`RedirectOnDomainErrorFilter`) | les jetons ne sortent jamais dans le corps |
| `SaveAndCommit` du dispatcher (`UniqueViolations`) | une violation d'unicité `23505` donne `UniqueConstraintConflict` (409) | l'index `ux_user_emails_verified_email` donne `EmailTaken` (422, UC-009 C3) | l'adresse vérifiée ailleurs en course est un refus métier, pas un conflit technique ; la connexion Google la traite comme `SIGN_IN_CONFLICT` |
| `user_emails` | UNIQUE sur `email` | UNIQUE **partiel** `WHERE verified_at IS NOT NULL` | seule une adresse vérifiée est unique : une adresse en attente ne bloque personne (UC-008 A4, audit M3) |
| `Infrastructure/Billing/Persistence` (configurations EF) | un module n'utilise jamais les types d'`Infrastructure` d'un autre module | `HasOne<UserRecord>()` et `HasOne<CountryRecord>()` d'`Identity` | seul moyen de déclarer en base les clés étrangères `credit_entries.user_id`, `credit_balances.user_id` (cascade à la suppression du compte) et `billing_countries.country_code` ; aucun autre type d'`Identity` n'est utilisé (UC-020, 2026-12-21) |
| `PUT /me/email` | limiteur par IP | limiteur **par compte** en mémoire (`email-user`) | borne les envois d'e-mail par compte ; à passer sur Redis avec plusieurs instances |
