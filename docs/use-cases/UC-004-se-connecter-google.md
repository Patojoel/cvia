# UC-004 : Se connecter avec Google

**Statut** : partie métier validée (2026-12-20)
**Module** : `Identity`
**Exigence PRD** : `AUTH-02` (écran E02 « Connexion », PRD §11)
**En tant que** visiteur qui a un compte Google, **je veux** me connecter avec lui, **pour** entrer sans attendre de code OTP.
**Coût en crédits** : 0. Aucun crédit offert ici : un compte Google sans numéro n'en reçoit pas (voir « Crédits »).
**Périmètre critique** : oui (authentification Google, données personnelles)

---

# Partie 1 : métier (`usecase-writer`)

## Avant et après

- **Avant** : le visiteur n'est pas connecté. Il a choisi sa langue (UC-001), puis, sur l'écran de connexion (E02), son pays dans la liste des pays et accepté les conditions.
- **Après, si tout va bien** : le visiteur est connecté sur ce téléphone et arrive sur l'accueil (E04). Si ce compte Google n'était lié à aucun compte, un compte est créé avec l'e-mail Google, le pays choisi en E02, la langue choisie en E01, le consentement et le code parrain éventuel ; le fait « compte créé » est annoncé.
- **Après, en cas de refus** : pas de connexion, pas de compte. Le visiteur reste sur l'écran de connexion et peut utiliser son numéro.

## Règles

| # | Règle (refus d'abord) | Exemple | Source |
|---|---|---|---|
| R1 | Seule une identité confirmée par Google connecte. Un refus ou une annulation ne crée rien. | Le visiteur ferme la fenêtre Google : retour à l'écran de connexion, rien n'est créé. | `AUTH-02` |
| R2 | La connexion Google ne démarre pas tant que le visiteur n'a pas accepté les conditions d'utilisation et la politique de données. | Conditions non acceptées : la connexion est refusée. | PRD §7 ; décision 2026-12-20 (comme UC-002) |
| R3 | Le pays envoyé avec la connexion Google est celui choisi dans la liste des pays de E02. Il doit être un pays actif. Il ne sert qu'à la création du compte. | Cameroun choisi : compte camerounais. Pays désactivé entre-temps : refus, aucun compte. | PRD §6, `AUTH-04` ; décision du user 2026-12-20 |
| R4 | Si l'e-mail Google est déjà celui d'un autre compte, aucun compte n'est créé et rien n'est lié. L'écran dit qu'un compte utilise déjà cet e-mail et invite à se connecter avec son numéro. | Compte créé par numéro avec l'e-mail awa@gmail.com, puis connexion Google avec awa@gmail.com : refus, aucun second compte. | décision 2026-12-20 (ne pas lier en silence) |
| R5 | Un compte Google a au plus un compte, même si deux connexions arrivent en même temps. | Double appui sur la connexion Google : un seul compte. | PRD §9 (`GoogleId`) |
| R6 | Un compte Google déjà lié connecte ce compte, sans changer son pays ni sa langue, et sans rattacher de code parrain. L'interface passe dans la langue du compte. | Retour d'un utilisateur Google en français, téléphone en anglais : connexion, interface en français. | `AUTH-02` ; décision 2026-12-20 (comme UC-003) |
| R7 | Un nouveau compte Google est créé sans numéro de téléphone, avec l'e-mail Google considéré comme vérifié. | Première connexion Google : l'e-mail apparaît dans le profil, sans lien de vérification ; aucun numéro. | `AUTH-02` ; décision 2026-12-20 |
| R8 | À la création, le code parrain retenu sur le téléphone est rattaché au compte tel quel, sans vérification. Un code absent ou inconnu ne bloque jamais l'inscription. | Code « AWA123 » retenu : compte créé avec ce code. | `PAY-04` ; décision du user 2026-12-20 |
| R9 | La création annonce « compte créé », jamais « numéro vérifié ». Une simple connexion n'annonce rien. | Première connexion Google : « compte créé » seul. | `AUTH-03` ; décision du user 2026-12-20 |
| R10 | Après la connexion, l'utilisateur reste connecté comme avec le code OTP (UC-005). | Fermer et rouvrir l'application : toujours connecté. | PRD §7 |

## Ce que l'écran dit en cas de refus

| Cas | Pourquoi | Quoi faire ensuite |
|---|---|---|
| Annulation par le visiteur (R1) | la connexion Google n'a pas été terminée | réessayer, ou se connecter avec son numéro |
| Google refuse ou ne répond pas (R1) | Google n'a pas confirmé l'identité | réessayer plus tard, ou se connecter avec son numéro |
| Conditions non acceptées (R2) | l'accord est nécessaire pour créer ou ouvrir un compte | lire et accepter les conditions |
| Pays non ouvert (R3) | le service n'est pas ouvert dans ce pays | choisir un pays de la liste, ou revenir plus tard |
| E-mail déjà utilisé (R4) | un compte existe déjà avec cet e-mail | se connecter avec son numéro de téléphone |
| Réseau coupé sur le téléphone | la connexion n'a pas atteint le service | vérifier la connexion, puis réessayer |

## Crédits

Un compte Google sans numéro peut se connecter, mais ne reçoit aucun crédit offert. Les 10 crédits offerts ne viennent qu'à la vérification d'un numéro jamais crédité ; ce numéro sera exigé avant tout paiement ou crédit offert, dans le cas d'usage « Ajouter et vérifier un numéro sur un compte Google » (avec `Billing`).

## Déroulement

1. Sur E02, le visiteur a choisi son pays et accepté les conditions (R2, R3). Il choisit la connexion Google.
2. Google confirme son identité (R1).
3. Compte Google connu : connexion (R6). Sinon : contrôle de l'e-mail (R4), création du compte (R3, R5, R7, R8) et annonce (R9).
4. Le visiteur est connecté (R10) et arrive sur l'accueil.

## Étapes de l'objet

| Étape | Demandée par | Confirmée par | Possible depuis | Informations à garder |
|---|---|---|---|---|
| Compte créé par Google | visiteur | Google, puis service | aucun compte lié à ce compte Google ni à cet e-mail | identifiant Google, e-mail vérifié, pays, langue, date, consentement (date, version des textes), code parrain éventuel |

## Pays et langue

Pays choisi dans la liste de E02 (pays actifs, paramétrés en base), langue choisie en E01, devise déduite du pays. La disponibilité de Google ne dépend pas du pays.

## Scénarios

**S1 (R1) : annulation**
- Étant donné l'écran de connexion
- Quand le visiteur ferme la fenêtre Google sans terminer
- Alors il revient à l'écran de connexion et aucun compte n'est créé

**S2 (R1) : Google indisponible**
- Étant donné Google qui ne répond pas
- Quand le visiteur tente la connexion Google
- Alors il voit que la connexion a échoué et peut utiliser son numéro

**S3 (R2) : conditions non acceptées**
- Étant donné les conditions non acceptées
- Quand le visiteur choisit la connexion Google
- Alors la connexion est refusée et aucun compte n'est créé

**S4 (R3) : pays inactif**
- Étant donné un compte Google jamais vu et un pays désactivé envoyé avec la connexion
- Quand Google confirme l'identité
- Alors aucun compte n'est créé et l'écran dit que le pays n'est pas ouvert

**S5 (R3, R7, R9) : première connexion Google**
- Étant donné un compte Google jamais vu, le Cameroun choisi en E02 et le français en E01
- Quand Google confirme l'identité
- Alors un compte camerounais en français est créé avec l'e-mail Google et sans numéro, « compte créé » est annoncé, et le visiteur arrive sur l'accueil

**S6 (R4) : e-mail déjà utilisé**
- Étant donné un compte existant avec l'e-mail awa@gmail.com, sans lien Google
- Quand un compte Google jamais vu avec awa@gmail.com est confirmé
- Alors aucun compte n'est créé, rien n'est lié, et l'écran invite à se connecter avec son numéro

**S7 (R6) : retour d'un utilisateur Google**
- Étant donné un compte en français lié à ce compte Google, un téléphone en anglais et un code parrain retenu
- Quand Google confirme l'identité
- Alors l'utilisateur est connecté, l'interface passe en français, et ses données sont inchangées

**S8 (R5) : deux connexions simultanées**
- Étant donné un compte Google jamais vu
- Quand deux confirmations Google arrivent en même temps
- Alors un seul compte existe et « compte créé » n'est annoncé qu'une fois

**S9 (R8) : code parrain transmis**
- Étant donné un compte Google jamais vu et le code parrain « AWA123 » retenu sur le téléphone
- Quand Google confirme l'identité
- Alors le compte est créé avec le code « AWA123 » rattaché

**S10 (R10) : la connexion dure**
- Étant donné un utilisateur qui vient de se connecter avec Google
- Quand il ferme puis rouvre l'application
- Alors il est toujours connecté

## Hors périmètre

- Ajouter et vérifier un numéro sur un compte Google (cas d'usage à écrire avec `Billing`, avant le premier crédit).
- Lier Google à un compte existant depuis le profil (cas d'usage à écrire).
- Ajouter un e-mail et le vérifier par lien (UC-008, UC-009).
- La vérification du code parrain et la récompense : `Referral` (phase 3).

## Questions ouvertes

| Question | Recommandation | Réponse du user |
|---|---|---|
| Un compte peut-il exister avec Google seul, sans numéro ? | Oui pour la connexion, mais numéro demandé (avec code OTP) avant tout paiement ou crédit offert. | Décision du user (2026-12-20) : oui ; numéro vérifié exigé avant tout paiement ou crédit offert |
| Crédits offerts (`AUTH-03`) pour un compte Google sans numéro ? | Seulement à la vérification d'un numéro jamais crédité. | Décision du user (2026-12-20) : recommandation validée |
| L'e-mail Google correspond à l'e-mail d'un compte existant : on lie les deux ou on crée un second compte ? | Ne pas lier en silence ; refuser et inviter à se connecter par numéro, puis lier Google depuis le profil (cas d'usage à ajouter). | Recommandation retenue par défaut (2026-12-20), à revoir si besoin |
| Le pays d'un compte Google : choisi sur l'écran de connexion, ou demandé après la première connexion Google ? | Demandé juste après la première connexion Google. | Décision (2026-12-20) : le pays choisi dans la liste de E02, envoyé avec la connexion Google, sans écran supplémentaire |

---

# Partie 2 : conception (`backend-architecture`)

**Statut** : conception proposée le 2026-12-20, en attente de l'accord du user. Le commun est dans `docs/use-cases/UC-001-006-identity-conception-commune.md`. Lot de construction : **5**.

**Choix** : flux OAuth « authorization code » **côté serveur**, avec PKCE (S256) et `state` dans un cookie court chiffré par Data Protection. Le front ne voit aucun jeton Google. Si `Google:ClientId` ou `Google:ClientSecret` manque, un **fake** fait le même parcours sans quitter l'application (Development et Test seulement ; démarrage refusé ailleurs).

## Agrégat

Deux agrégats dans une transaction (**exception à valider**, Q1) : `User` (création éventuelle) et `Session.Open`.

| Règle | Place | Erreur (redirection `{Frontend:BaseUrl}/auth?error=<CODE>`) |
|---|---|---|
| R1 | callback : `error=access_denied` → annulation ; `state` absent, différent (comparaison en temps constant) ou cookie expiré → refus ; `IGoogleIdentityProvider.ExchangeCode` valide l'`id_token` (signature JWKS, `iss`, `aud`, `exp`) | `GOOGLE_CANCELLED`, `GOOGLE_STATE_INVALID`, `GOOGLE_UNAVAILABLE` |
| R2 | `start` : `termsVersion` requis ; `Consent.Give` à la création compare à la version en vigueur | `INVALID_REQUEST`, `TERMS_NOT_ACCEPTED` |
| R3 | `Country.EnsureAvailable` à la **création** (le pays a pu être désactivé entre-temps) ; le pays ne sert qu'à la création | `COUNTRY_NOT_AVAILABLE` |
| R4 | handler : `EmailIsTaken(email)` avant la création, **et** `UNIQUE (email)` dans `user_emails` | `EMAIL_ALREADY_USED` (course : `SIGN_IN_CONFLICT`) |
| R5 | `UNIQUE (google_id)` dans `user_google_identities` (une course devient `ConflictError`) | `SIGN_IN_CONFLICT` |
| R6 | handler : `FindByGoogleId` trouve le compte → aucune écriture sur `User` ; pays, langue et code parrain envoyés sont ignorés | |
| R7 | `User.RegisterWithGoogle` : sans numéro, `user_emails.verified_at = now`. Si Google dit `email_verified = false`, refus (Q4) | `GOOGLE_EMAIL_NOT_VERIFIED` |
| R8 | `user_registrations.referral_code` = code du cookie `cvia_google`, sans vérification | |
| R9 | `RegisterWithGoogle` enregistre `UserRegistered` (`SignUpMethod = google`), **jamais** `PhoneNumberVerified` | |
| R10 | `Session.Open` + cookies `cvia_at` et `cvia_rt`, comme UC-003 | |

## Tables

Écrites à la création : `users` (`phone_number` nul), `user_registrations`, `user_emails`, `user_google_identities` ; à chaque connexion : `sessions`, `session_states`, `session_completed_steps`, `session_refresh_tokens` ; `outbox_messages` (1 ligne à la création). Aucune nouvelle table (créées au lot 3).

## Contrat

`GET /api/v1/auth/google/start?country=CM&language=fr&termsVersion=2026-12-20&referralCode=AWA123` : `AllowAnonymous` (visiteur), limiteur `auth-ip`. C'est une navigation du navigateur, pas un appel `fetch`.

- Paramètres : `country` (`^[A-Z]{2}$`), `language` (`fr` | `en`), `termsVersion` (1 à 32), `referralCode` facultatif (`^[A-Za-z0-9]{1,32}$`). Invalides → 302 `/auth?error=INVALID_REQUEST`.
- Effet : `state` (32 octets aléatoires) et `code_verifier` (32 octets, base64url) générés ; cookie `cvia_google` (Data Protection, `Path=/api/v1/auth/google`, **SameSite=Lax**, 10 min) avec `state`, `code_verifier`, pays, langue, version des conditions, code parrain et échéance.
- Réponse : 302 vers `https://accounts.google.com/o/oauth2/v2/auth?client_id=…&redirect_uri={Google:RedirectUri}&response_type=code&scope=openid%20email&state=…&code_challenge=…&code_challenge_method=S256&prompt=select_account`. Avec le fake : 302 vers `{Google:RedirectUri}?code=fake&state=…`.

`GET /api/v1/auth/google/callback?code=…&state=…` (ou `?error=access_denied`) : `AllowAnonymous` (retour de Google, protégé par `state` + PKCE), limiteur `auth-ip`.

- Effet : cookie `cvia_google` lu, vérifié puis **effacé** ; commande `SignInWithGoogleCommand(AuthorizationCode, CodeVerifier, CountryCode, UiLanguage, TermsVersion, ReferralCode)` ; le handler appelle `ExchangeCode`, puis connecte ou crée.
- Succès : cookies `cvia_at` et `cvia_rt`, puis 302 vers `{Frontend:BaseUrl}/app`. Les cookies Strict posés ici sont bien enregistrés ; le document `/app` n'en a pas besoin, et les appels `fetch` suivants (même origine) les envoient.
- Refus : 302 vers `{Frontend:BaseUrl}/auth?error=<CODE>` (`RedirectOnDomainErrorFilter`), sans aucune donnée personnelle dans l'URL. L'URL vient de l'option `Frontend:BaseUrl`, **jamais** de la requête ; aucun paramètre `returnUrl` n'est accepté (pas de redirection ouverte).
- `Idempotency-Key` : non.

## Crédits

Aucun (compte sans numéro, voir « Crédits » de la partie 1).

## Tâche de fond

Sans objet. Le relais livre `UserRegistered` (aucun abonné aujourd'hui).

## Ports externes

| Port | Adapter prévu | En cas de panne |
|---|---|---|
| `IGoogleIdentityProvider` | `GoogleOAuthIdentityProvider` : client HTTP typé, échange du code sur `https://oauth2.googleapis.com/token`, validation de l'`id_token` par la JWKS de Google (`Microsoft.IdentityModel.Protocols.OpenIdConnect`), résilience standard **sans nouvel essai sur POST**, délai de 10 s. Fake `FakeGoogleIdentityProvider` (identité de démo fixe : `fake-google-demo`, `demo.google@cvia.local`) si l'identifiant ou le secret manque, en Development et Test seulement. | `GoogleSignInUnavailable` (`ServiceUnavailableError`) → `/auth?error=GOOGLE_UNAVAILABLE` ; rien n'est créé |

Options : `Google:ClientId`, `Google:ClientSecret` (secret), `Google:RedirectUri` (`http://localhost:5173/api/v1/auth/google/callback` en local, par le proxy Vite ; à déclarer telle quelle dans la console Google), `Frontend:BaseUrl`.

## Lectures

Aucune nouvelle (`GET /me` : UC-003).

## Événements

| Fait (au passé) | `IDomainEvent` ou `IIntegrationEvent` | Qui réagit |
|---|---|---|
| `UserRegistered` (`identity.user_registered`), `SignUpMethod = google` | `IIntegrationEvent` (outbox) | personne aujourd'hui ; `Referral` plus tard |

## Pas d'écriture

1. `User.RegisterWithGoogle` : tests unitaires R7, R8, R9.
2. `SignInWithGoogleHandler` avec `ConfigurableGoogleIdentityProvider` : S4, S5, S6, S7, S9 ; Google en panne (S2).
3. Unicités `google_id` et `email` : tests d'intégration (S8 : deux connexions simultanées, un seul compte, un seul `UserRegistered`).
4. `GoogleOAuthIdentityProvider` : test de l'URL d'autorisation (PKCE, `state`, `redirect_uri` lue dans les options) et de la validation de l'`id_token` (`aud` ou `iss` faux, expiré, `email_verified` faux) avec une JWKS de test.
5. Cookie `cvia_google` (Data Protection) et `RedirectOnDomainErrorFilter`.
6. Endpoints : E2E avec le fake, start → callback → `/app` + cookies → `GET /me` (S5, S10) ; annulation (S1) ; `state` faux ; e-mail déjà pris (S6) ; démarrage refusé en Production sans identifiant Google.

## Questions techniques

Voir la conception commune §15 : **Q1** (exceptions, bloquante), Q4 (`email_verified = false`), Q10 (même origine en production), Q14 (clés Data Protection).
