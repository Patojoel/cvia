# UC-020 et UC-021 : Crédits de bienvenue et solde

**Statut** : terminé le 2026-12-21 (partie métier et conception validées par le user, Q1 à Q4 et T1 à T4)
**Module** : `Billing` (réagit à `identity.phone_number_verified`, publié par `Identity`)
**Exigence PRD** : `AUTH-03` (PRD §5 R10), `PAY-01` pour le solde
**UC-020** : **en tant que** nouvel utilisateur qui vient de prouver son numéro, **je veux** recevoir des crédits offerts, **pour** essayer le service sans payer.
**UC-021** : **en tant que** utilisateur connecté, **je veux** voir mon solde et l'historique de mes crédits, **pour** savoir ce qu'il me reste.
**Coût en crédits** : 0. UC-020 **écrit** des crédits (5 offerts au Cameroun) ; UC-021 ne fait que lire.
**Périmètre critique** : oui (crédits, propriété des données)

Deux actions, offrir et voir, dans une seule fiche : sans le solde, les crédits offerts sont invisibles (décision du user 2026-12-21, comme UC-008 et UC-009). Le PRD n'est pas dans le dépôt. Le nombre de crédits vient de la décision du user (2026-12-21) : **5 crédits**, et non les 10 notés jusqu'ici d'après `AUTH-03`. Les autres règles reprennent les décisions déjà prises (UC-003, UC-004) ; les écarts sont marqués `[HYPOTHÈSE]`.

---

# Partie 1 : métier

## Avant et après

- **Avant** : un numéro vient d'être prouvé par un code OTP, à l'inscription par numéro (UC-003) ou par l'ajout du numéro à un compte Google (UC-012). Le fait « numéro vérifié » est annoncé.
- **Après, si tout va bien** : le compte reçoit 5 crédits offerts. Ils apparaissent dans son solde et dans l'historique de ses crédits, avec la mention « crédits de bienvenue ».
- **Après, si le numéro a déjà reçu ses crédits** : rien n'est écrit. Le solde ne change pas.

## Règles

| # | Règle (refus d'abord) | Exemple | Source |
|---|---|---|---|
| R1 | Un numéro ne reçoit les crédits de bienvenue qu'une fois, pour toujours, même si le compte est supprimé puis recréé avec ce numéro. | Awa supprime son compte et se réinscrit avec le même numéro : aucun crédit offert. | `AUTH-03` ; UC-003 Q « une seule fois par numéro » (empreinte gardée, décision 2026-12-20) |
| R2 | Un compte Google sans numéro ne reçoit rien. Les crédits arrivent quand il ajoute un numéro jamais crédité (UC-012). | Compte Google créé : solde 0. Numéro ajouté : 5 crédits. | UC-004 Q « crédits offerts » (décision du user 2026-12-20) |
| R3 | Le nombre de crédits de bienvenue est réglé par pays, en base : 5 au Cameroun. C'est le pays du compte qui compte. | Compte camerounais : 5 crédits. Le réglage passe à 3 : les comptes suivants reçoivent 3, ceux déjà crédités gardent 5. | décision du user 2026-12-21 (5 ; Q1 : réglage par pays) |
| R4 | Les crédits de bienvenue expirent 90 jours après leur attribution. Les crédits achetés n'expirent pas. | Offerts le 21/12/2026 à 10 h : utilisables jusqu'au 21/03/2027 à 10 h. | PRD §5 R10 ; décision du user 2026-12-21 (Q2) |
| R5 | Une même annonce reçue deux fois n'offre les crédits qu'une fois. | Panne réseau, l'annonce « numéro vérifié » est livrée deux fois : solde 5, pas 10. | backend `CLAUDE.md` I.3 (livraison au moins une fois) |
| R6 | Un crédit offert ne se retire ni ne se modifie : toute correction est une nouvelle ligne de l'historique. | Erreur d'attribution : une ligne de correction, jamais une ligne effacée. | backend `CLAUDE.md` I.8 (grand livre immuable) |
| R7 | L'utilisateur n'a rien à faire. Les crédits arrivent d'eux-mêmes, quelques secondes après la vérification au plus. | Inscription, puis accueil : le solde affiche 5 dès le premier rafraîchissement. | `[HYPOTHÈSE]` |
| R8 | (UC-021) Le solde est la somme des crédits de l'historique du compte. Il n'est jamais négatif. Seul le titulaire voit son solde et son historique. | 5 offerts : solde 5. Un autre compte ne voit rien de ce solde. | `PAY-01` ; backend `CLAUDE.md` (propriété, solde jamais négatif) |
| R9 | (UC-021) L'historique liste les mouvements, du plus récent au plus ancien : date, nature (« crédits de bienvenue »…), montant, et l'échéance des crédits offerts. | « 21/12/2026 · Crédits de bienvenue · +5 · expirent le 21/03/2027 ». | `PAY-01` ; `[HYPOTHÈSE]` (présentation) |
| R10 | (UC-021) Le solde s'affiche sur l'accueil (E04) et dans l'onglet Crédits (E17), avec l'historique dans l'onglet Crédits. | Accueil : « 5 crédits ». | PRD §11 E04, E17 |
| R11 | (UC-021) À la première arrivée des crédits de bienvenue, l'accueil le dit une fois : « 5 crédits offerts pour commencer ». Le message ne revient plus sur ce téléphone. | Première visite après l'inscription : message ; visite suivante : solde seul. | décision du user 2026-12-21 (Q3) ; « une fois par téléphone » `[HYPOTHÈSE]` |
| R12 | (UC-021) Tant qu'un compte n'a pas de numéro, l'application lui dit combien de crédits l'attendent et comment les recevoir : au premier écran de la bienvenue, à l'import d'un ancien CV, sur l'accueil, dans l'onglet Crédits, et à la place de « Recharger mes crédits » partout où son solde est trop court. R2 ne change pas. | Compte Google : « 5 crédits offerts vous attendent. Vérifiez votre numéro pour les recevoir. » Pays qui n'offre rien : aucun message. | décision du user 2026-12-28 (choix B) |
| R13 | (UC-021) Tout prix dit ce qui en est offert, avant le clic. Les crédits offerts partent en premier (UC-024). Un solde trop court ne promet rien. | 5 offerts, action à 3 : « 3 crédits offerts ». 12 crédits dont 1 offert : « 3 crédits dont 1 offert ». Aucun offert : « 3 crédits ». Action sans coût : « Gratuit ». | demande du user 2026-12-28 |

## Déroulement

1. `Identity` annonce « numéro vérifié », avec le compte et l'empreinte du numéro (jamais le numéro lui-même).
2. `Billing` vérifie que cette empreinte n'a jamais reçu de crédits de bienvenue (R1, R5).
3. `Billing` écrit 5 crédits offerts dans l'historique du compte, avec leur échéance de 90 jours (R3, R4).
4. Le solde du compte les compte aussitôt (UC-021).

## Étapes de l'objet

| Étape | Demandée par | Confirmée par | Possible depuis | Informations à garder |
|---|---|---|---|---|
| Crédits de bienvenue offerts | système (« numéro vérifié ») | `Billing` | empreinte jamais créditée | compte, empreinte du numéro, montant, date, échéance |

## Pays et langue

Varie : le nombre de crédits de bienvenue, réglé par pays en base (R3 ; 5 au Cameroun). Ne varie pas : une fois par numéro, 90 jours. Aucun texte n'est envoyé : la mention « crédits de bienvenue » est traduite à l'affichage.

## Scénarios

**S1 (R3, R4) : inscription par numéro**
- Étant donné un numéro jamais crédité
- Quand il est vérifié à l'inscription, le 21/12/2026
- Alors le compte reçoit 5 crédits offerts, qui expirent le 21/03/2027

**S2 (R2) : compte Google qui ajoute son numéro**
- Étant donné un compte Google sans numéro, solde 0
- Quand il ajoute un numéro jamais crédité
- Alors il reçoit 5 crédits

**S3 (R1) : numéro déjà crédité**
- Étant donné un numéro qui a déjà reçu ses crédits sur un compte supprimé
- Quand il est vérifié pour un nouveau compte
- Alors aucun crédit n'est offert

**S4 (R5) : annonce livrée deux fois**
- Étant donné une annonce « numéro vérifié » déjà traitée
- Quand elle est livrée une seconde fois
- Alors le solde reste à 5

**S5 (R4) : expiration**
- Étant donné 5 crédits offerts le 21/12/2026 et non utilisés
- Quand on est le 22/03/2027
- Alors ils ne comptent plus dans le solde (l'expiration est écrite par une tâche du système, cas d'usage à part)

**S6 (R8, R10) : voir son solde**
- Étant donné un compte qui a reçu 5 crédits de bienvenue
- Quand il ouvre l'accueil ou l'onglet Crédits
- Alors il voit « 5 crédits », et l'historique montre la ligne « Crédits de bienvenue, +5, expirent le 21/03/2027 »

**S7 (R8) : le solde d'un autre**
- Étant donné deux comptes
- Quand l'un lit son solde
- Alors il ne voit que ses propres crédits

**S8 (R11) : le message de bienvenue, une fois**
- Étant donné un compte qui vient de recevoir ses crédits
- Quand il ouvre l'accueil, puis y revient
- Alors le message « 5 crédits offerts pour commencer » s'affiche la première fois seulement

**S9 (R12) : compte Google, avant et après son numéro**
- Étant donné un compte camerounais créé avec Google, sans numéro
- Quand il ouvre la bienvenue
- Alors il lit « 5 crédits offerts vous attendent » et un bouton « Vérifier mon numéro »
- Et une fois le code juste, il voit « On ajoute vos crédits offerts », puis « 5 crédits offerts pour commencer », sans recharger la page

**S10 (R13) : savoir qu'on utilise ses crédits offerts**
- Étant donné un compte avec 5 crédits offerts
- Quand il va importer son ancien CV
- Alors le bouton dit « Lire mon CV, 3 crédits offerts » et l'écran « Payé avec vos crédits offerts : 3 utilisés, il vous en restera 2 »

## Hors périmètre

- Dire à l'avance qu'un numéro a déjà reçu les crédits (R1) : l'écran prévient seulement « offre valable une seule fois par numéro ». Si rien n'arrive après la vérification, il dit que ce numéro a sans doute déjà reçu ses crédits.

- Écrire l'expiration des crédits offerts (tâche du système, cas d'usage à part).
- Les packs, la recharge Mobile Money, la réservation et le débit des crédits (cas d'usage suivants de `Billing`).
- Les comptes vérifiés avant l'existence de `Billing` (Q4).

## Questions ouvertes

| # | Question | Recommandation | Réponse du user |
|---|---|---|---|
| Q1 | Les 5 crédits sont-ils les mêmes dans tous les pays ? | Un réglage en base par pays, 5 au Cameroun. On change la valeur sans déploiement, et on ouvre un pays sans toucher au code. | Décision du user (2026-12-21) : réglage en base par pays |
| Q2 | Les crédits offerts expirent-ils après 90 jours, comme le notait le glossaire d'après le PRD (R10) ? | Oui, 90 jours. L'expiration elle-même s'écrit plus tard (tâche du système). | Décision du user (2026-12-21) : 90 jours |
| Q3 | Faut-il dire à l'utilisateur qu'il a reçu ses crédits, au-delà du solde affiché ? | Un message une seule fois sur l'accueil : « 5 crédits offerts pour commencer ». | Décision du user (2026-12-21) : message une fois sur l'accueil (R11) |
| Q4 | Les comptes déjà vérifiés avant `Billing` (seulement en développement aujourd'hui) reçoivent-ils les crédits ? | Non : il n'y a pas encore d'utilisateur réel. La base de démo est recréée avec ses crédits. | Recommandation retenue par défaut (2026-12-21) |

---

# Partie 2 : conception

**Statut** : validée par le user le 2026-12-21. Écrite par la session principale (pas d'agent, décision du user).

## Agrégats

Nouveau module `Billing`, dans chaque couche (`CvIa.Domain.Billing`, `CvIa.Application.Billing`…). Il ne connaît aucun type d'`Identity` : il reçoit l'événement, et c'est tout.

- **`CreditAccount`** (racine, clé `UserId`) : le compte de crédits d'un utilisateur.
  - Il porte le solde disponible (`Available`, jamais négatif) et les mouvements ajoutés pendant la transaction.
  - `CreditAccount.Open(userId)` crée un compte vide au premier mouvement. Un compte sans mouvement n'a pas de ligne : solde 0.
  - `GrantWelcomeBonus(entryId, credits, now, policy)` ajoute un mouvement `welcome_bonus` de `+credits` avec l'échéance `now + 90 jours` (R4), et augmente `Available`. Il refuse un montant `<= 0` (erreur de programmation, pas un refus métier).
  - Un mouvement (`CreditEntry`) ne se modifie jamais. Le repository ne fait qu'insérer des lignes (R6).
- **`WelcomeBonusPolicy`** : la durée de validité (90 jours), la même partout (« ne varie pas »).
- **Une fois par numéro** (R1) : le port `IWelcomeBonusGrants` garde les empreintes déjà créditées : `HasBeenGranted(fingerprint)` et `Add(fingerprint, now)`. Ce n'est pas un agrégat : c'est un registre d'unicité, protégé par la clé primaire.

| Règle | Place | Effet |
|---|---|---|
| R1 | handler : `HasBeenGranted(fingerprint)` vrai, rien n'est écrit ; course perdue sur la clé primaire, la transaction est annulée et le relais réessaie, puis trouve l'empreinte | aucun crédit |
| R2 | rien à coder : un compte Google n'annonce `PhoneNumberVerified` qu'en ajoutant un numéro (UC-012) | |
| R3 | handler : `IWelcomeBonusSettings.CreditsFor(countryCode)` lit le réglage du pays **du compte** ; pas de ligne ou 0, rien n'est écrit et l'empreinte n'est pas gardée | 5 au Cameroun |
| R4 | `CreditAccount.GrantWelcomeBonus` : `expires_at = now + 90 jours` | |
| R5 | relais : `processed_events` (consommateur `billing.grant_welcome_bonus`) ; et R1 en second filet | |
| R6 | repository : insertion seule dans `credit_entries` | |
| R7 | relais d'outbox, toutes les quelques secondes | |
| R8 | lecture filtrée par le `UserId` du JWT ; `CHECK (available >= 0)` | |

## Tables

| Table | Colonnes | Nombre (7 max) | Clés, index, contraintes |
|---|---|---|---|
| `credit_entries` (grand livre) | `id uuid`, `user_id uuid`, `kind text`, `amount integer`, `source_id uuid NULL`, `expires_at timestamptz NULL`, `created_at timestamptz` | 7 | PK `id` ; FK `users(id)` ON DELETE CASCADE ; `ix_credit_entries_user_created (user_id, created_at DESC)` ; `CHECK (kind IN ('welcome_bonus'))`, `CHECK (amount <> 0)` |
| `credit_balances` (solde en cache) | `user_id uuid`, `available integer`, `version integer` | 3 | PK `user_id` ; FK `users(id)` ON DELETE CASCADE ; `CHECK (available >= 0)` ; `version` jeton de concurrence |
| `welcome_bonus_grants` | `phone_number_fingerprint bytea`, `granted_at timestamptz` | 2 | PK `phone_number_fingerprint`. **Pas de `user_id`** : la ligne survit à la suppression du compte (R1) |
| `billing_countries` (réglages par pays) | `country_code char(2)`, `welcome_bonus_credits integer` | 2 | PK `country_code` ; FK `countries(code)` ; `CHECK (welcome_bonus_credits >= 0)` ; seed `CM = 5` |

- Les crédits sont des **unités**, pas de l'argent : `integer`, sans devise. Les prix des packs (UC-022) seront en `bigint` `_minor` avec leur devise.
- `source_id` reste `NULL` pour un crédit de bienvenue : l'empreinte n'a rien à faire dans le grand livre. Il servira au paiement, à la tâche IA, au parrainage.
- `kind` vaut `welcome_bonus`, et non le `bonus` de la liste du skill `table-design` : le parrainage aura `referral_bonus`. La contrainte s'élargira avec chaque cas d'usage.
- Le solde se calcule en lisant `credit_balances`. `available` est écrit dans la même transaction que le mouvement (skill `table-design`, règle 3).

Migration `BillingCredits` : 4 tables nouvelles, un seed. Elle ne détruit rien.

## Contrat

**`GET /api/v1/me/credits`** : le solde et l'historique (UC-021). `RequireAuthorization`, pas de limiteur particulier (lecture).

- `Response` 200 (`CreditsResponse`) :
  ```json
  { "balance": 5,
    "entries": [ { "id": "…", "kind": "welcome_bonus", "amount": 5,
                   "createdAt": "2026-12-21T10:00:00Z", "expiresAt": "2027-03-21T10:00:00Z" } ],
    "pendingWelcomeBonus": 0 }
  ```
- `pendingWelcomeBonus` (R12) : le réglage du pays du compte s'il n'a pas de numéro, sinon 0. Un nombre à afficher, pas un droit : seul `GrantWelcomeBonus` offre des crédits (R1, R2).
- `entries` : les 50 plus récents, du plus récent au plus ancien (R9), pour l'accueil et les rappels.
- `GET /me/credits/entries?page=&size=` (2027-01-01) : tout l'historique, page par page (`size` 1 à 50, 10 par défaut). Réponse `{ entries, page, total }` ; une page qui n'existe pas devient la plus proche. Erreurs : 400, 401, 429 (60 lectures par minute et par compte).
- Compte sans mouvement : `{ "balance": 0, "entries": [] }`, jamais 404.
- Erreurs : 401.

Aucune route d'écriture : les crédits de bienvenue arrivent par l'événement.

## Crédits

Écriture de `+5` (réglage du pays) une fois par empreinte de numéro. Aucun débit.

## Tâche de fond

Le relais d'outbox existant livre `identity.phone_number_verified` au nouveau consommateur `WhenPhoneNumberVerified` (`Application/Billing/Subscribers/`, nom stable `billing.grant_welcome_bonus`). Il appelle `ICommandDispatcher.Send(GrantWelcomeBonusCommand)`. Le dispatcher rejoint la transaction du relais (`CurrentTransaction`), si bien que les crédits et la ligne `processed_events` sont écrits ensemble ou pas du tout.

`GrantWelcomeBonusCommand(UserId, PhoneNumberFingerprint, CountryCode)` → handler :

1. `HasBeenGranted(fingerprint)` : oui, fin (R1).
2. `CreditsFor(countryCode)` : 0, fin (R3).
3. `accounts.Find(userId) ?? CreditAccount.Open(userId)`, puis `GrantWelcomeBonus(ids.New(), credits, now, policy)`.
4. `grants.Add(fingerprint, now)`, `accounts.Save(account)`.

## Ports externes

Aucun.

## Lectures

`GetMyCredits` (`Queries/GetMyCredits`), port `IMyCreditsReader`, deux requêtes LINQ `AsNoTracking` sur **une table chacune** (skill `ef-query`) : `credit_balances` par clé, puis `credit_entries` par `user_id` avec `ORDER BY created_at DESC LIMIT 50` sur l'index `ix_credit_entries_user_created`. Toutes deux filtrées par le `UserId` du JWT (R8). R12 : le handler lit aussi le compte (`GetMeQuery` d'`Identity`) et, sans numéro, `IWelcomeBonusSettings.CreditsFor(pays)` par clé primaire.

## Événements

| Fait | Type | Qui réagit |
|---|---|---|
| `PhoneNumberVerified` (`identity.phone_number_verified`) : `UserId`, `PhoneNumberFingerprint`, **`CountryCode`** (ajouté, T1), `OccurredAt` | `IIntegrationEvent` (outbox) | `Billing` : `WhenPhoneNumberVerified` → `GrantWelcomeBonus` |

`Billing` n'annonce rien pour l'instant : le front relit le solde.

## Front

- Lecture RTK Query `useGetMyCreditsQuery` (tag `Credits`), module `modules/candidate/credits`.
- Accueil (E04) : le solde (« 5 crédits ») ; onglet Crédits (E17) : le solde et l'historique, à la place de « Votre solde apparaîtra ici ».
- R7 : le solde arrive quelques secondes après la vérification. L'accueil relit `GET /me/credits` à l'ouverture et quand l'onglet reprend le focus (`refetchOnFocus`) ; si le numéro est vérifié et le solde à 0 sans mouvement, une relecture après 3 s, une fois.
- R11 : le message « 5 crédits offerts pour commencer » s'affiche si l'historique a un `welcome_bonus` et que la clé locale `cvia.welcomeBonusSeen.<userId>` est absente ; il la pose en s'affichant. « Une fois par téléphone » = une fois par navigateur.
- Mention traduite : `kind` → `pages.credits.kinds.welcome_bonus` (FR, EN).
- R12 : `WaitingCreditsView` (carte) et `TopUpAction` (bouton d'un solde trop court) ouvrent la feuille du numéro. `addPhoneNumberAsync` et `changeCountryAsync` relisent les crédits ; `useCreditsRecheck` attend leur arrivée (3 s, une fois).
- R13 : `priceOf` (règle pure, `credits/models/Price.ts`), `CreditPrice` (étiquette, sur tout bouton payant) et `useCreditPrice` (le même texte dans une phrase). Aucun écran n'écrit un prix en crédits lui-même.
- Les crédits offerts vus dans la bienvenue ne s'annoncent plus sur l'accueil (R11).

## Pas d'écriture (TDD)

1. `CreditAccount.GrantWelcomeBonus` : S1 (montant, échéance 90 jours, solde), montant `<= 0` refusé (unit).
2. `GrantWelcomeBonusHandler` avec fakes : S1, S2 (compte déjà ouvert), S3 (empreinte déjà gardée), réglage à 0 ou absent (R3).
3. Persistance : mouvement inséré et solde écrit ; `CHECK (available >= 0)` ; empreinte en double refusée (intégration). Migration relue.
4. Relais : l'événement livré deux fois ne crédite qu'une fois (S4, intégration avec le vrai relais).
5. Lecture `GetMyCredits` : solde et historique triés (S6), compte vide (0, `[]`), un autre compte ne voit rien (S7) (intégration).
6. E2E HTTP : inscription par numéro → relais → `GET /me/credits` renvoie 5 et la ligne `welcome_bonus` (S1, S6).
7. Front : solde sur l'accueil et l'onglet Crédits, historique, message une fois (S8).

Seed de démo : `billing_countries` (CM = 5) par la migration. Le compte de démo reçoit ses crédits en passant par l'inscription, comme un vrai compte (Q4).

## Questions techniques

| # | Question | Recommandation | Réponse du user |
|---|---|---|---|
| T1 | Le pays du compte (R3) est dans `Identity`. Comment `Billing` le connaît-il ? | L'ajouter à `PhoneNumberVerified` (`CountryCode`). L'événement porte ce dont l'abonné a besoin, et `Billing` ne lit rien d'`Identity`. Les messages déjà émis sans pays (développement seulement, Q4) n'offrent rien. | Décision du user (2026-12-21) : comme recommandé |
| T2 | Le solde : un cache `credit_balances` écrit avec chaque mouvement, ou la somme du grand livre à chaque lecture ? | Le cache, comme le veut le skill `table-design` : `CHECK (available >= 0)` garantit R8 en base, et la réservation (UC-025) s'appuiera sur sa `version`. | Décision du user (2026-12-21) : comme recommandé |
| T3 | Les crédits de bienvenue expirés (S5) comptent encore dans le solde tant que UC-024 n'écrit pas l'expiration. | Accepté : aucun compte n'aura 90 jours avant UC-024. Noté dans le backlog. | Décision du user (2026-12-21) : comme recommandé |
| T4 | Audit `backend-security` (crédits, périmètre critique) et tu as demandé « sans agents ». | Je le fais moi-même à l'étape 6, comme pour UC-012. | Décision du user (2026-12-21) : comme recommandé |

## Écart à la conception

- `WelcomeBonusPolicy` n'existe pas : la durée de 90 jours est la constante `CreditAccount.WelcomeBonusValidity`, puisqu'elle ne varie pas (KISS).
- Les configurations EF de `Billing` déclarent leurs clés étrangères avec `UserRecord` et `CountryRecord` d'`Identity`. C'est le seul lien d'`Infrastructure.Billing` vers `Identity`, noté dans `docs/domains.md`.

## Lecture (2026-12-21)

`EXPLAIN (ANALYZE, BUFFERS)` sur un PostgreSQL 17 jetable, migré par les vraies migrations, avec 20 000 comptes, 200 000 mouvements et 20 000 soldes :

| Lecture | Plan | Tampons |
|---|---|---|
| solde : `credit_balances WHERE user_id = @p` | `Index Scan using pk_credit_balances` | 3 |
| historique : `credit_entries WHERE user_id = @p ORDER BY created_at DESC, id DESC LIMIT 50` | `Bitmap Index Scan on ix_credit_entries_user_created`, puis tri des seules lignes du compte | 13 |

Index présents (`pg_indexes`) : `pk_credit_balances`, `pk_credit_entries`, `ix_credit_entries_user_created`, `pk_welcome_bonus_grants`, `pk_billing_countries`. Rien à ajouter.

## Audit sécurité (2026-12-21)

Fait par la session principale (T4), selon la grille de `backend-security` : propriété, crédits, événements, entrées non fiables, données personnelles.

**0 critique, 0 important.**

| Point vérifié | Constat |
|---|---|
| Propriété (IDOR) | `GET /me/credits` n'a aucun paramètre : `UserId` vient du jeton, et les deux lectures filtrent par lui. Un autre compte lit 0 et `[]` (E2E S7). |
| Écriture des crédits | Aucune route : seul le consommateur interne de l'outbox écrit. Un client ne peut ni choisir le montant, ni le compte, ni l'empreinte. |
| Une fois par numéro | Contrôle `HasBeenGranted` puis clé primaire sur l'empreinte : une course perd sur `23505` ; le relais réessaie et ne trouve plus rien à offrir. La ligne survit à la suppression du compte (pas de `user_id`, pas de FK). |
| Rejeu | `processed_events` d'abord, R1 ensuite (intégration S4 : 1 mouvement, solde 5). |
| Solde négatif | `ck_credit_balances_available` (testé en intégration), en plus du domaine. |
| Grand livre | Insertion seule par le code ; `ck_credit_entries_amount` (≠ 0) et `ck_credit_entries_kind` (liste fermée). |
| Événement malformé | Base64 illisible : `FormatException`, le relais réessaie puis abandonne après `MaxAttempts` (journalisé, sans contenu). Ancien message sans `CountryCode` : 0 crédit, rien d'écrit. |
| Données personnelles | Ni numéro ni empreinte dans les logs, les réponses ou le grand livre ; l'empreinte (HMAC) reste dans `welcome_bonus_grants`. |

Mineurs, notés et acceptés :

- **m1** : chaque nouveau numéro réellement reçu (une nouvelle SIM) donne 5 crédits. Les limites de l'OTP par appareil et par IP freinent la collecte, sans l'empêcher. À surveiller en bêta (nombre de comptes par appareil).
- **m2** : changer la clé HMAC `Identity:Secrets:HashingKey` change toutes les empreintes : chaque numéro pourrait alors recevoir ses crédits une seconde fois. Une rotation de cette clé devra recalculer `welcome_bonus_grants`.
- **m3** (suite du m3 de UC-012) : le montant suit le pays du compte. Un compte Google choisit son pays à l'inscription ; quand deux pays offriront des montants différents, il pourra choisir le plus généreux. Sans effet tant que seul le Cameroun est ouvert ; à trancher avec UC-007b.
- **m4** : l'immuabilité du grand livre repose sur le code (aucun déclencheur en base). Un accès SQL direct pourrait modifier une ligne.

## Clôture (2026-12-21)

| Vérification | Résultat |
|---|---|
| Unit `Billing` | 13 / 13 (dont `UserTests` 17 / 17 pour l'événement) |
| Intégration (`WelcomeBonusTests`, vrai relais) | rouge, puis 6 / 6 |
| E2E (`MyCreditsTests`) | rouge, puis 3 / 3 |
| Suite complète `dotnet test --solution CvIa.slnx` | 650 / 650 |
| `dotnet build -c Release` | 0 avertissement, 0 erreur |
| `dotnet format --verify-no-changes` | vert |
| Front `npm run check` | lint vert, 59 / 59, build vert |

Migration `BillingCredits` relue (4 tables, seed `CM = 5`, rien de détruit). `CvIa.Api.http` : `GET /me/credits`. Données de démo : `billing_countries` par la migration ; un compte de démo reçoit ses crédits en s'inscrivant (Q4).
