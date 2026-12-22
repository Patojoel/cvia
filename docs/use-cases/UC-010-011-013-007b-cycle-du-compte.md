# UC-010, UC-011, UC-013, UC-007b : le cycle du compte

> UC-010 : supprimer son compte. UC-011 : l'effacer 30 jours plus tard (tâche du système).
> UC-013 : lier Google à un compte existant. UC-007b : changer le pays du compte.
>
> Mode light, sans agents. Décisions du user le 2026-12-21 :
> - suppression « bloquée, sans retour » : toutes les sessions sont fermées, la connexion est refusée, l'effacement a lieu au jour 30, aucune annulation ;
> - compte Google sans numéro : la suppression se confirme en repassant par Google ; un compte avec numéro la confirme par un code SMS ;
> - pays : « construire, garde-fous inclus ».

---

# Partie 1 : métier

## UC-010 Supprimer son compte

| # | Règle |
|---|---|
| R1 | Un compte avec numéro confirme par un code envoyé **sur son propre numéro**, dans la langue du compte. Le code ne sert qu'à cela : un code de connexion ou d'ajout de numéro ne supprime rien, et ce code ne connecte personne. |
| R2 | Un compte sans numéro (Google) confirme en se reconnectant avec **le même** compte Google ; un autre compte Google est refusé (`GOOGLE_ACCOUNT_MISMATCH`). |
| R3 | Sans retour : aucune annulation. La réponse donne la date d'effacement (`purgeAfter`, demande + 30 jours). |
| R4 | Le compte est bloqué tout de suite : le jeton d'accès encore valide est refusé (401), le renouvellement ferme la session (`ACCOUNT_DELETION_PENDING`), une nouvelle connexion est refusée (`ACCOUNT_DELETION_PENDING`). |
| R5 | Les cookies de session sont effacés ; ce téléphone oublie le compte et revient à la connexion avec « Votre compte est supprimé ». |

## UC-011 Effacer les comptes supprimés

| # | Règle |
|---|---|
| R1 | 30 jours après la demande, la tâche du système efface le compte et **tout ce qui lui appartient** (cascade en base : sessions, e-mail, Google, crédits, paiements, changements de pays, suppression). |
| R2 | Restent : l'empreinte du numéro qui a reçu les crédits de bienvenue (UC-020 R1, sans lien au compte) et les codes déjà émis (empreinte, sans compte : `requested_by` passe à NULL). |
| R3 | Rejouer ne fait rien ; un compte pas encore dû n'est pas touché. Après l'effacement, le numéro peut ouvrir un nouveau compte (sans nouveaux crédits de bienvenue). |

## UC-013 Lier Google

| # | Règle |
|---|---|
| R1 | Un compte connecté sans Google lié passe par Google ; au retour, le compte Google est lié et sert ensuite à se connecter. |
| R2 | Un compte Google déjà lié à un autre compte est refusé (`GOOGLE_ACCOUNT_TAKEN`) ; un compte qui a déjà Google : `GOOGLE_ALREADY_LINKED`. |
| R3 | Le compte vient de la session, jamais de l'adresse. Le retour se fait sur le profil : `?google=linked` ou `?error=<CODE>`. |
| R4 | L'e-mail du compte n'est pas modifié par le lien (écart : l'e-mail reste celui d'UC-008). |

## UC-007b Changer de pays

| # | Règle |
|---|---|
| R1 | Seul un pays **ouvert** se choisit (`COUNTRY_NOT_AVAILABLE`). Tant que seul le Cameroun est ouvert, le pays reste en lecture seule à l'écran. |
| R2 | Le même pays : 204, rien ne change. |
| R3 | Refusé pendant un paiement en attente (`PAYMENT_PENDING`). |
| R4 | Au plus un changement tous les 30 jours (`COUNTRY_CHANGE_TOO_SOON`). |
| R5 | Le numéro et le solde restent ; packs, prix et moyens de paiement suivent le nouveau pays (relus à chaque lecture). |

## Écarts au choix du user

- « Reconnexion Google de moins de 5 minutes » : réalisé **à l'instant** (la confirmation passe par Google au moment de la suppression), ce qui est plus strict.
- Le texte du SMS de suppression est propre à ce cas (ressource `DeletionBody`, FR et EN).

---

# Partie 2 : conception

## Domaine (`Identity`)

- `OneTimeCodePurpose` : `sign_in`, `add_phone_number`, `delete_account`, vérifié avec le compte qui a demandé le code.
- `User` : `RequestDeletion`, `LinkGoogle`, `ChangeCountry`, `IsDueForPurge`, `EnsureNotBeingDeleted`.
- `Session.Revoke` ferme une session au renouvellement d'un compte bloqué.

## Tables

| Table | Colonnes | Rôle |
|---|---|---|
| `one_time_code_contexts` | + `purpose` (CHECK) ; FK `requested_by_user_id` passe à SET NULL | but du code |
| `user_deletions` | 3 (user_id PK, requested_at, confirmed_by `sms`/`google`), index `requested_at` | la demande de suppression (le compte est bloqué tant qu'elle existe) |
| `user_country_changes` | 5 (id, user_id, from_country, to_country, changed_at), index `(user_id, changed_at DESC)` | historique, sert à la règle des 30 jours |

## Contrat

| Route | Réponse |
|---|---|
| `POST /me/deletion/code` `{channel}` | 200 `{channel, expiresInSeconds, resendAfterSeconds}` ; limiteur `otp-ip` |
| `POST /me/deletion` `{code}` | 200 `{purgeAfter}`, cookies de session effacés ; limiteur `auth-ip` |
| `GET /auth/google/start?intent=link\|delete` | 302 vers Google (session exigée, sinon `/auth?error=SIGN_IN_REQUIRED`) |
| `PUT /me/country` `{countryCode}` | 204 |

## Blocage

`JwtBearerEvents.OnTokenValidated` lit `GetAccountAccessQuery` (le compte existe et n'a pas de demande de suppression) à chaque requête authentifiée : deux lectures par clé primaire.

## Lecture d'un autre module

`ChangeCountry` lit `HasPendingPaymentQuery` de `Billing` (un module lit ailleurs par une query).

## Tâche de fond

`AccountPurgeService` (toutes les `Identity:Purge:IntervalMinutes`, 60) : comptes dont la demande date de 30 jours, `PurgeDeletedAccount` pour chacun dans sa propre transaction. Le journal ne contient ni l'id du compte ni de donnée personnelle.

## Front

- Profil : bannière de retour (lien Google réussi, refus traduit), ligne « Compte Google » (lier), pays en menu s'il existe un autre pays ouvert, « Supprimer mon compte » ouvre une feuille : code SMS puis « Supprimer définitivement », ou « Confirmer avec Google ».
- Connexion : `ACCOUNT_DELETED` et `ACCOUNT_DELETION_PENDING` traduits.
- Après un changement de pays, le profil, les packs et les moyens de paiement se relisent.

---

# Partie 3 : réalisation

- Migration `20261221200122_AccountLifecycle` : `purpose` rempli pour les codes existants (`add_phone_number` si un compte les a demandés, sinon `sign_in`), FK en SET NULL, deux tables. Relue ; CA1861 corrigé ; appliquée en local. Les clés étrangères de toutes les tables d'un compte vers `users` sont en cascade (vérifié sur la base).
- Tests : unitaires `Identity/AccountLifecycleTests` (18), `RenewSessionTests` (R5) ; E2E `Http/AccountLifecycleTests` (14) : suppression par SMS, blocage du jeton, du renouvellement et de la connexion, code d'un autre but refusé, compte sans numéro renvoyé vers Google, suppression par Google (bon et mauvais compte), départ sans session, effacement à 30 jours avec cascade, numéro réutilisable, lien Google (réussi et compte pris), pays (ouvert, 30 jours, fermé, paiement en attente).

## Audit de sécurité (session principale)

0 critique, 0 important.

| # | Constat | Suite |
|---|---|---|
| m1 | Le départ Google `intent=delete` est un GET. Un site tiers ne peut pas le déclencher pour la victime : le cookie de session est `SameSite=Strict` et n'est pas envoyé lors d'une navigation venue d'un autre site (le départ répond `SIGN_IN_REQUIRED`). Le compte voyage ensuite dans le cookie d'état chiffré (Lax). | Ajouter `prompt=select_account` (ou `max_age=0`) au départ `delete`, pour que Google demande toujours le compte, avant l'agrégateur réel. |
| m2 | Une lecture en base à chaque requête authentifiée (blocage). | Mettre en cache (Redis, quelques secondes) si la charge le demande. |
| m3 | Les messages d'outbox déjà relayés gardent l'id d'un compte effacé (pas de donnée personnelle). | Purger l'outbox traitée par ancienneté (tâche à prévoir). |
| m5 | Un paiement confirmé après l'effacement du compte (message d'outbox en attente) ne trouve plus de compte : le consommateur échoue et le message reste en erreur. | Ignorer un compte absent dans `PurchaseCredits`, ou refuser la suppression pendant un paiement en attente (comme UC-007b R3). |
| m4 | UC-008 m7 : l'e-mail du compte est libéré par la cascade ; les liens de confirmation échus d'un compte vivant restent. | Inchangé. |

## Clôture (2026-12-21)

Terminés en mode light, sans agents.
