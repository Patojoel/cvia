# UC-003 : Se connecter avec le code OTP

**Statut** : partie métier validée (2026-12-20)
**Module** : `Identity` (crédits offerts donnés plus tard par `Billing`)
**Exigence PRD** : `AUTH-01`, `AUTH-03` (écran E03 « Code OTP », PRD §11)
**En tant que** visiteur qui a reçu un code OTP, **je veux** le saisir, **pour** être connecté à mon compte, créé à cette occasion si c'est ma première fois.
**Coût en crédits** : 0. Ce cas d'usage n'écrit aucun crédit : il annonce « numéro vérifié », et `Billing` offrira les 10 crédits (voir « Crédits »).
**Périmètre critique** : oui (authentification, données personnelles)

---

# Partie 1 : métier (`usecase-writer`)

## Avant et après

- **Avant** : un code OTP a été envoyé à ce numéro (UC-002) et le visiteur n'est pas connecté.
- **Après, si tout va bien** : le visiteur est connecté sur ce téléphone et arrive sur l'accueil (E04). Si le numéro n'avait pas de compte, le compte est créé avec le numéro, le pays, la langue, le consentement et le code parrain éventuel ; les faits « compte créé » et « numéro vérifié » sont annoncés.
- **Après, en cas de refus** : pas de connexion, pas de compte. Le nombre de tentatives restantes diminue si le code est faux.

## Règles

| # | Règle (refus d'abord) | Exemple | Source |
|---|---|---|---|
| R1 | Un code faux est refusé et le nombre de tentatives restantes est affiché. | 1er code faux : « 2 tentatives restantes ». | `AUTH-01` |
| R2 | Au 3e code faux, le code est annulé et le numéro est bloqué 15 minutes : ni saisie ni nouveau code. | 3e code faux à 10 h 00 : tout est refusé jusqu'à 10 h 15 min 00 s. | `AUTH-01` ; annulation du code : décision 2026-12-20 |
| R3 | Les 3 tentatives comptent sur le code en cours. Un nouveau code (renvoi) repart à 3 tentatives. | 2 erreurs sur le code A, renvoi du code B : 3 tentatives sur B. | décision 2026-12-20 |
| R4 | Un code n'est plus accepté 5 minutes après son envoi. | Envoyé à 10 h 00 : accepté à 10 h 04 min 59 s, refusé à 10 h 05 min 00 s. | `AUTH-01` |
| R5 | Un code ne sert qu'une fois. Un code remplacé par un renvoi n'est plus accepté. | Code déjà utilisé, ressaisi une heure plus tard : refusé. | décision 2026-12-20 |
| R6 | Un numéro sans compte crée un compte, avec le pays choisi à la demande du code (UC-002), la langue choisie au premier lancement (UC-001) et le consentement donné en E02. | Nouveau numéro, Cameroun, anglais : compte camerounais en anglais. | `AUTH-01`, `AUTH-04`, PRD §9 |
| R7 | À la création du compte, le code parrain retenu sur le téléphone (lien ou saisie facultative en E02) est rattaché au compte tel quel, sans vérification. Un code absent ou inconnu ne bloque jamais l'inscription. | Code « AWA123 » retenu : compte créé avec ce code. Code « ZZZ » : compte créé quand même. | `PAY-04` ; décision du user 2026-12-20 |
| R8 | Un numéro a au plus un compte, même si deux vérifications arrivent en même temps. | Deux validations simultanées du même code : un seul compte. | PRD §9, `AUTH-03` |
| R9 | Un numéro qui a déjà un compte connecte ce compte, sans changer son pays ni sa langue, et sans rattacher de code parrain. L'interface passe dans la langue du compte. | Compte en français, téléphone réglé en anglais en E01 : connexion, interface en français. | `AUTH-01` ; décisions 2026-12-20 |
| R10 | Seule la création d'un compte annonce « compte créé » et « numéro vérifié ». Une simple connexion n'annonce aucun des deux. | Retour d'un inscrit : aucun fait annoncé, solde inchangé. | `AUTH-03` ; décision du user 2026-12-20 |
| R11 | Si le réseau coupe après la validation, la même vérification renvoyée par le même téléphone dans les 60 s connecte sans nouveau code. Au-delà, un nouveau code est demandé. | Validation à 10 h 00 min 00 s, réponse perdue, renvoi à 10 h 00 min 40 s : connecté. Renvoi à 10 h 01 min 01 s : refusé. | décision 2026-12-20 ; durée de 60 s `[HYPOTHÈSE]` |
| R12 | Après la connexion, l'utilisateur reste connecté sur ce téléphone jusqu'à sa déconnexion ou la fin de sa session (UC-005). | Fermer et rouvrir l'application : toujours connecté. | PRD §7 |

## Ce que l'écran dit en cas de refus

| Cas | Pourquoi | Quoi faire ensuite |
|---|---|---|
| Code faux (R1) | le code ne correspond pas | vérifier le message reçu et ressaisir ; tentatives restantes affichées |
| 3e code faux (R2) | trop d'erreurs, le numéro est bloqué par sécurité | attendre la fin du délai (temps restant affiché), puis demander un nouveau code |
| Code expiré (R4) | le code a plus de 5 minutes | demander un nouveau code |
| Code déjà utilisé ou remplacé (R5) | ce code n'est plus valable | utiliser le dernier code reçu, ou en demander un nouveau |
| Code non reçu | le message peut tarder ou ne pas arriver | attendre la fin du compte à rebours puis renvoyer, essayer l'autre canal s'il existe, ou corriger le numéro |
| Réseau coupé sur le téléphone | la vérification n'a pas atteint le service | vérifier la connexion ; le code saisi reste affiché, la vérification repart d'un geste (R11) |

## Crédits

Les 10 crédits offerts à l'inscription (`AUTH-03`, PRD §5 R10 : 90 jours) ne sont **pas** écrits ici. `Billing` les offrira en réponse à « numéro vérifié », une seule fois par numéro, pour toujours. Tant que `Billing` n'existe pas, le compte est créé sans crédits visibles.

## Déroulement

1. Le visiteur saisit les 6 chiffres. La vérification part dès le 6e chiffre.
2. Le service contrôle le blocage (R2), la validité (R4, R5), puis le code (R1, R3).
3. Numéro sans compte : création du compte (R6, R7, R8) et annonce des faits (R10).
4. Le visiteur est connecté (R12) et arrive sur l'accueil.

## Étapes de l'objet

| Étape | Demandée par | Confirmée par | Possible depuis | Informations à garder |
|---|---|---|---|---|
| Code utilisé | visiteur | service | code envoyé, valable, non bloqué | heure d'utilisation, téléphone |
| Code expiré | temps (5 min) | service | code envoyé | aucune |
| Code épuisé, numéro bloqué | visiteur (3e erreur) | service | code envoyé | fin du blocage |
| Compte créé | visiteur | service | aucun compte pour ce numéro | numéro E.164 vérifié, pays, langue, date, consentement (date, version des textes), code parrain éventuel |

## Pays et langue

Varient : le pays du compte (choisi avec l'indicatif), la langue d'interface (choisie au premier lancement, ou celle du compte existant), et la devise que le pays détermine. Ne varient pas : 6 chiffres, 5 minutes, 3 tentatives, 15 minutes.

## Scénarios

**S1 (R1) : code faux**
- Étant donné un code valable et aucune erreur
- Quand le visiteur saisit un code faux
- Alors il est refusé et l'écran indique 2 tentatives restantes

**S2 (R2) : troisième erreur**
- Étant donné 2 codes faux déjà saisis sur le code en cours
- Quand le visiteur saisit un 3e code faux
- Alors le numéro est bloqué 15 minutes et le code n'est plus accepté, même juste

**S3 (R3) : un renvoi repart à 3 tentatives**
- Étant donné 2 erreurs sur le code A, puis un code B reçu
- Quand le visiteur saisit un code faux pour B
- Alors l'écran indique 2 tentatives restantes, sans blocage

**S4 (R4) : juste avant l'expiration**
- Étant donné un code envoyé à 10 h 00
- Quand le visiteur le saisit à 10 h 04 min 59 s
- Alors il est connecté

**S5 (R4) : à l'expiration**
- Étant donné un code envoyé à 10 h 00
- Quand le visiteur le saisit à 10 h 05 min 00 s
- Alors il est refusé et invité à demander un nouveau code

**S6 (R5) : code remplacé**
- Étant donné un code A remplacé par un code B
- Quand le visiteur saisit A
- Alors A est refusé

**S7 (R6, R10) : première inscription**
- Étant donné un numéro sans compte, le Cameroun et l'anglais choisis
- Quand le visiteur saisit le bon code
- Alors un compte camerounais en anglais est créé, « compte créé » et « numéro vérifié » sont annoncés, et le visiteur arrive sur l'accueil

**S8 (R7) : code parrain transmis sans vérification**
- Étant donné un numéro sans compte et le code parrain « ZZZ » retenu sur le téléphone
- Quand le visiteur saisit le bon code
- Alors le compte est créé avec le code « ZZZ » rattaché

**S9 (R9, R10) : retour d'un inscrit**
- Étant donné un numéro qui a un compte en français, un téléphone en anglais et un code parrain retenu
- Quand l'utilisateur saisit le bon code
- Alors il est connecté, l'interface passe en français, aucun code parrain n'est rattaché et aucun fait n'est annoncé

**S10 (R8) : deux vérifications simultanées**
- Étant donné un numéro sans compte
- Quand deux vérifications du même bon code arrivent en même temps
- Alors un seul compte existe et « numéro vérifié » n'est annoncé qu'une fois

**S11 (R11) : réponse perdue, renvoi dans les 60 s**
- Étant donné une vérification réussie à 10 h 00 min 00 s dont la réponse n'est pas arrivée
- Quand le même téléphone renvoie la même vérification à 10 h 00 min 40 s
- Alors il est connecté au même compte, sans second compte

**S12 (R11) : renvoi trop tard**
- Étant donné la même situation
- Quand le renvoi arrive à 10 h 01 min 01 s
- Alors il est refusé comme code déjà utilisé

**S13 (R12) : la connexion dure**
- Étant donné un utilisateur qui vient de se connecter
- Quand il ferme puis rouvre l'application
- Alors il est toujours connecté

## Hors périmètre

- L'envoi du code (UC-002), la connexion Google (UC-004).
- L'écriture des 10 crédits offerts et leur expiration : `Billing` (`AUTH-03`), en réponse à « numéro vérifié ».
- La vérification du code parrain et la récompense : `Referral` (phase 3, `PAY-04`).
- Le refus de connexion d'un compte en cours de suppression : ajouté avec UC-010.
- Le contenu de l'accueil (solde, score du CV global, derniers CV) : modules `Billing` et `Cv`.

## Questions ouvertes

| Question | Recommandation | Réponse du user |
|---|---|---|
| « Une seule fois par numéro » (`AUTH-03`) contredit `AUTH-05` (« suppression de toutes les données personnelles sous 30 jours ») : pour refuser les crédits à une réinscription, il faut garder une trace du numéro. | Garder seulement une empreinte du numéro (non réversible), sans autre donnée, à valider juridiquement. À porter par `Billing`. | Recommandation retenue par défaut (2026-12-20), à revoir si besoin |
| Les « 3 tentatives » comptent-elles par code ou par numéro sur une période ? | Sur le code en cours ; le blocage de 15 min vise le numéro. | Recommandation retenue par défaut (2026-12-20), à revoir si besoin |
| Un numéro dont le compte est en cours de suppression se reconnecte : on annule la suppression ou on refuse ? | Refuser la connexion et expliquer que le compte est en cours de suppression ; à écrire avec UC-010. | Recommandation retenue par défaut (2026-12-20), à revoir si besoin |
| Compte existant, mais langue choisie au premier lancement différente de celle du compte : laquelle garder ? | Celle du compte ; elle se change dans le profil. | Recommandation retenue par défaut (2026-12-20), à revoir si besoin |
| Réseau coupé après la validation : le code est déjà utilisé, le téléphone ne le sait pas. | Accepter de nouveau la même vérification du même téléphone pendant 60 s, sinon demander un nouveau code. | Recommandation retenue par défaut (2026-12-20), à revoir si besoin |
| Faut-il un mot de passe ? Le PRD n'en prévoit aucun. | Non au MVP. | Décision du user (2026-12-20) : pas de mot de passe au MVP |
| Parrainage : code saisi à l'inscription, ou seul le lien compte ? | Lien retenu sur le téléphone et rattaché à la création du compte ; saisie manuelle en option sur l'écran de connexion ; jamais après l'inscription. | Décision du user (2026-12-20) : recommandation validée ; code retenu et transmis, vérifié plus tard par `Referral` |
| Crédits offerts : à la création du compte ou à la vérification du numéro ? | À la vérification d'un numéro jamais crédité. | Décision du user (2026-12-20) : à la vérification d'un numéro jamais crédité, par `Billing` |

---

# Partie 2 : conception (`backend-architecture`)

**Statut** : conception proposée le 2026-12-20, en attente de l'accord du user. Le commun est dans `docs/use-cases/UC-001-006-identity-conception-commune.md`. Lot de construction : **3** (avec l'ouverture de session et `GET /me`).

## Agrégat

Trois agrégats dans une même transaction (**exception à valider**, Q1 de la conception commune) : utiliser le code, créer le compte et ouvrir la session réussissent ou échouent ensemble.

- `OneTimeCode.Verify(candidateHash, deviceId, now, policy)` : chaque saisie est une intention `verified`, terminée `confirmed` ou `rejected` (`one_time_code_states` + `one_time_code_completed_steps`). Le dernier code du numéro est chargé **sous le verrou du numéro**, comme en UC-002 : deux vérifications simultanées passent l'une après l'autre (S10).
- `User.RegisterWithPhone(...)` si aucun compte n'a ce numéro ; sinon, connexion du compte existant, **sans rien modifier** (R9).
- `Session.Open(...)` : étape `opened` et premier refresh token (30 jours).

| Règle | Place | Erreur |
|---|---|---|
| R1 | `OneTimeCode.Verify` : empreinte différente → intention rejetée **enregistrée** (`IRecordedRefusal`) | 422 `OTP_INVALID` + `remainingAttempts` |
| R2 | `OneTimeCode.Verify` : au 3e rejet, blocage de 15 min (enregistré) ; ensuite, toute saisie est refusée | 422 `PHONE_NUMBER_LOCKED` + `retryAfterSeconds` |
| R3 | les rejets se comptent **par code** ; un nouveau code (UC-002) repart à 3 | |
| R4 | `OneTimeCode.Verify` : `now >= expires_at` (accepté à 4 min 59 s, refusé à 5 min 00 s) ; aussi quand aucun code n'existe pour ce numéro | 422 `OTP_EXPIRED` |
| R12 (ajoutée à l'audit sécurité, I2) | `OneTimeCode.Verify`, **avant toute autre règle** : un `deviceId` différent de celui qui a demandé le code (ou absent) → refus, **sans rien enregistrer** (aucun rejet compté, donc aucun blocage provoqué par un tiers) | 422 `OTP_EXPIRED` (même réponse que « aucun code », rien n'est révélé) |
| R5 | `OneTimeCode.Verify` : code déjà utilisé (hors R11) ; un code remplacé n'est jamais chargé, il est donc refusé comme un code faux (Q5) | 422 `OTP_NO_LONGER_VALID` |
| R6 | `User.RegisterWithPhone` : pays, langue et version des conditions lus dans `one_time_code_contexts` (choisis en UC-002), consentement daté de la création | |
| R7 | `User.RegisterWithPhone` : `referralCode` de la requête gardé tel quel dans `user_registrations.referral_code`, sans vérification | |
| R8 | verrou du numéro + `UNIQUE` partiel sur `users.phone_number` (une course restante devient `ConflictError` 409) | |
| R9 | handler : `FindByPhone` trouve le compte → aucune écriture sur `User` ; `Response.uiLanguage` = langue du compte | |
| R10 | `UserRegistered` et `PhoneNumberVerified` sont enregistrés **seulement** par `RegisterWithPhone` | |
| R11 | `OneTimeCode.Verify` : code déjà utilisé, même `device_id` (cookie `cvia_device`) que la première utilisation, `now < première utilisation + 60 s` **et code saisi identique au code** (comparé par `FixedTimeEquals`, audit M1) → vérification confirmée de nouveau, compte existant reconnecté, nouvelle session | refusé au-delà : `OTP_NO_LONGER_VALID` |
| R12 | `Session.Open` + cookies `cvia_at` (15 min) et `cvia_rt` (30 jours) | |

## Tables

Écrites : `one_time_code_states`, `one_time_code_completed_steps` ; `users` (5), `user_registrations` (4) à la création ; `sessions` (3), `session_states` (5), `session_completed_steps` (6), `session_refresh_tokens` (6) ; `outbox_messages` (2 lignes à la création). Colonnes et index : conception commune §3. `user_emails` et `user_google_identities` sont créées dans le même lot, pour `GET /me` (Google : UC-004).

## Contrat

`POST /api/v1/auth/otp/verify` : `AllowAnonymous` (visiteur qui prouve son numéro), limiteur `auth-ip`, en-tête `X-CvIa-Request: 1` requis.

- `Request` (`SignInWithOtpRequest`) : `phoneNumber` (E.164, `^\+[1-9][0-9]{6,14}$`, celui construit en UC-002), `code` (`^[0-9]{6}$`), `referralCode` facultatif (`^[A-Za-z0-9]{1,32}$`). Ids du compte, de la session et des étapes générés par le backend ; l'appareil est lu dans `cvia_device`.
- `Response` 200 (`SignedInResponse`, corps public) : `{ userId, uiLanguage, accessTokenExpiresAt }`. Les jetons ne sont **que** dans `Set-Cookie` : `cvia_at` (Path `/api`, 15 min) et `cvia_rt` (Path `/api/v1/auth/session`, 30 jours), HttpOnly, SameSite=Strict, Secure (option).
- `Idempotency-Key` : non. Le rejeu réseau est couvert par R11.
- Erreurs : 400, 403 `CSRF_HEADER_MISSING`, 409 (course sur l'unicité du numéro), 422 (tableau ci-dessus), 429 `TOO_MANY_REQUESTS`.

`GET /api/v1/me` : utilisateur connecté (cookie `cvia_at` ou en-tête `Authorization`).

- `Response` 200 (`MeReadModel`) : `{ id, countryCode, uiLanguage, phoneNumber (E.164 ou null), email (ou null), hasGoogleSignIn }`. Le numéro complet n'est renvoyé qu'à son propriétaire ; le front le masque à l'affichage.
- Erreurs : 401 (pas de jeton, ou jeton expiré : le front renouvelle), 404 si le compte n'existe plus.

## Crédits

Aucune écriture. `PhoneNumberVerified` permettra à `Billing` d'offrir les 10 crédits plus tard (une fois par empreinte de numéro).

## Tâche de fond

Le relais d'outbox (lot 1) livre `UserRegistered` et `PhoneNumberVerified`. Sans abonné aujourd'hui, ils sont marqués traités aussitôt.

## Ports externes

| Port | Adapter prévu | En cas de panne |
|---|---|---|
| `IIdentityHasher` | `HmacIdentityHasher` | sans objet |
| `IAccessTokenIssuer` | `JwtAccessTokenIssuer` | sans objet |
| `IRefreshTokenGenerator` | `RandomRefreshTokenGenerator` | sans objet |

## Lectures

| Query | Tables lues | Moyen |
|---|---|---|
| `GetMe` | 3 (`users`, `user_emails`, `user_google_identities`) | SQL pur (`SqlQuery`), `WHERE u.id = {userId}` |

## Événements

| Fait (au passé) | `IDomainEvent` ou `IIntegrationEvent` | Qui réagit |
|---|---|---|
| `UserRegistered` (`identity.user_registered`) : `UserId`, `CountryCode`, `UiLanguage`, `SignUpMethod = phone`, `ReferralCode?`, `OccurredAt` | `IIntegrationEvent` (outbox) | personne aujourd'hui ; `Referral` plus tard |
| `PhoneNumberVerified` (`identity.phone_number_verified`) : `UserId`, `PhoneNumberFingerprint`, `OccurredAt` | `IIntegrationEvent` (outbox) | personne aujourd'hui ; `Billing` plus tard (crédits offerts) |

## Pas d'écriture

1. `OneTimeCode.Verify` : tests unitaires R1 à R5 et R11 (bornes de S1 à S6, S11, S12).
2. `User.RegisterWithPhone` (invariant « numéro ou Google », événements) : tests unitaires R6, R7, R10.
3. `Session.Open` : test unitaire (échéance à 30 jours).
4. Tables `user*` et `session*`, repositories, `OutboxWriter` branché dans `Save`, migration `UsersAndSessions` : tests d'intégration (unicité du numéro → `ConflictError`, deux vérifications simultanées → un seul compte et un seul `PhoneNumberVerified`, S10).
5. `IAccessTokenIssuer`, `IRefreshTokenGenerator`, lecture du JWT depuis `cvia_at` dans `AuthenticationExtensions`.
6. `SignInWithOtpHandler` avec fakes : S7, S8, S9.
7. Endpoint + `SessionCookies` : E2E code → cookies → `GET /me` (S7, S13), retour d'un inscrit (S9), 3e erreur (S2).
8. `GetMe` : test E2E d'abord, puis `SqlGetMeReader` ; rapport `query-perf`.

## Questions techniques

Voir la conception commune §15 : **Q1** (exceptions, bloquante), Q5 (code remplacé), Q6 (pays désactivé entre la demande et la vérification), Q11 (clé HMAC stable), Q13 (format du code parrain).
