# Modules backend

| Module | Rôle | Commandes | Queries | Statut |
|---|---|---|---|---|
| Identity | comptes, OTP, JWT, Google, profil | existantes : `RequestOtpCode` (UC-002, lot 2), `SignInWithOtp` (UC-003, lot 3), `RenewSession` (UC-005, lot 4), `LogOut` (UC-006, lot 4) ; `SignInWithGoogle` (UC-004, lot 5), `ChangeUiLanguage` (UC-007a : `PUT /me/ui-language`, 204, rejouée une fois sur conflit de version, aucune migration, aucun événement) | existantes : `ListActiveCountries` (lot 1), `GetMe` (UC-003, lot 3) | conçu (2026-12-20), validé par le user (2026-12-21) ; lots 1 à 5 écrits (outbox, relais, CSRF, limiteurs, `countries`, `IOtpSender`, `RequestOtpCode`, `SignInWithOtp`, `GetMe`, `User`, `Session.Open`, `Session.Renew` (rotation, grâce de 60 s du jeton précédent, rejeu qui révoque la famille), `Session.LogOut` (idempotente), `Session.Restore`, `ISessionRepository.FindByRefreshTokenHash`, `POST /auth/session/refresh`, `DELETE /auth/session`, `User.RegisterWithGoogle`, `IUserRepository.FindByGoogleId` et `EmailIsTaken`, `User.ChangeUiLanguage` et `IUserRepository.Get` (UC-007a), `IGoogleIdentityProvider` (adapter réel `GoogleOAuthIdentityProvider`, fake `FakeGoogleIdentityProvider` en Development et Test sans identifiants), `GET /auth/google/start` et `/callback` (302), cookie `cvia_google` (Data Protection, Lax), `RedirectOnDomainErrorFilter`, options `Google` et `Frontend`, cookies `cvia_at`/`cvia_rt`, cookie `cvia_device` signé) ; voir `docs/use-cases/UC-001-006-identity-conception-commune.md` |
| Cv | CV global, CV adaptés, versions, lettres | aucune | aucune | à faire |
| JobOffers | lecture et extraction des offres, cache | aucune | aucune | à faire |
| Ai | port IA, prompts versionnés, tâches IA, coûts | aucune | aucune | à faire |
| Billing | crédits, packs, paiements, webhooks | aucune | aucune | à faire |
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
