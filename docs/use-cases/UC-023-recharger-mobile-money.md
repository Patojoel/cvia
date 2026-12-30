# UC-023 : Recharger ses crédits par Mobile Money

**Statut** : partie métier et conception écrites le 2026-12-21 (mode light, sans agents). Q1 à Q4 tranchées par le user.
**Module** : `Billing`
**Exigence PRD** : `PAY-01` (écrans E17 et E18), PRD §6 (paiements par pays), §7 (« aucune perte ni double crédit »), §10 (`POST /payments`, `GET /payments/{id}`, `POST /webhooks/payments/{provider}`), §14 (« paiement en attente »)
**En tant que** candidat connecté avec un numéro vérifié, **je veux** acheter un pack de crédits en Mobile Money, **pour** générer mes CV adaptés.
**Coût en crédits** : 0 (il en ajoute).
**Périmètre critique** : oui (paiements, webhooks d'un fournisseur, crédits).

---

# Partie 1 : métier

## Avant et après

- **Avant** : le candidat est connecté, il a un numéro vérifié, et son pays a des packs (UC-022) et au moins un opérateur ouvert.
- **Après, si tout va bien** : le fournisseur a confirmé le paiement ; le pack est payé une fois, au prix affiché ; ses crédits sont dans le solde, sans échéance.
- **Après, en cas de refus** : aucun crédit, aucun argent pris par nous ; l'écran dit pourquoi et ce qu'il peut faire.

## Règles

| # | Règle | Exemple | Source |
|---|---|---|---|
| R1 | Il faut un **numéro vérifié** sur le compte pour payer. | Compte Google sans numéro : « Ajoutez votre numéro pour recharger » (UC-012). | UC-022 m4 ; glossaire (compte Google) |
| R2 | Le pack est **relu en base** et doit être un pack **du pays du compte**. Ni le prix ni les crédits ne viennent du téléphone. | Un id de pack d'un autre pays : « Ce pack n'existe pas ». | UC-022 m1 ; backend/CLAUDE.md (prix relu en base) |
| R3 | Le prix et les crédits sont **figés à la création** du paiement. L'écran d'attente montre ce prix-là. | Le pack passe de 2 500 à 3 000 FCFA pendant l'attente : il paie 2 500 et reçoit 30 crédits. | UC-022 m2 |
| R4 | L'**opérateur** doit être ouvert dans le pays du compte (réglage en base). Au Cameroun : MTN MoMo et Orange Money. | Opérateur fermé : « Ce moyen de paiement n'est pas disponible ». | PRD §6 ; **Q4** |
| R5 | Le **numéro qui paie** est prérempli avec celui du compte, et modifiable. Il suit le format national du pays du compte. | Il paie avec le MoMo de sa sœur : il change le numéro. | **Q2** |
| R6 | **Un seul paiement en attente** à la fois. | Deux appuis rapides sur « Payer » : un seul message sur le téléphone. | PRD §7 (aucun double crédit) ; `[HYPOTHÈSE]` |
| R7 | Un paiement **renvoyé** (réseau coupé) n'en crée pas un second : c'est le même, avec la même réponse. | Il appuie, le réseau coupe, l'appli renvoie : un seul paiement. | PRD §10 (`Idempotency-Key`) |
| R8 | Les crédits n'arrivent **qu'après la confirmation du fournisseur** : son message signé, ou son état redemandé par nous. Jamais sur la parole du téléphone. | | PRD `PAY-01`, §7 ; backend/CLAUDE.md (seul un webhook signé crédite) |
| R9 | Une confirmation d'un **autre montant** ou d'une autre devise que le montant figé ne crédite rien. | Confirmé 250 au lieu de 2 500 : échoué. | PRD §7 |
| R10 | Une confirmation **ne crédite qu'une fois**, même reçue plusieurs fois. | Le fournisseur renvoie son message 3 fois : 30 crédits, pas 90. | PRD §7, §14 |
| R11 | Sans réponse au bout de **10 minutes**, le paiement est « expiré » pour le candidat. Une confirmation qui arrive plus tard **crédite quand même**. | Validé au bout de 12 min : les crédits arrivent, l'écran passe à « confirmé ». | **Q3** ; PRD §14 |
| R12 | Les crédits achetés **n'expirent pas**. | | PRD R10 |
| R13 | Un refus (code secret faux, solde Mobile Money insuffisant, annulation) donne « échoué », sans crédit. Il peut recommencer. | | PRD §14 |
| R14 | Si le fournisseur ne répond pas au lancement, **rien n'est enregistré** et il peut réessayer. | « Le paiement est momentanément indisponible ». | PRD §7 |
| R15 | Un même **numéro payeur** reçoit au plus **5 demandes par heure**, tous comptes confondus. Une demande qui n'est jamais partie (fournisseur indisponible) ne compte pas. | Une 6e demande dans l'heure : « Ce numéro a déjà reçu plusieurs demandes ». | user, 2026-12-27 |

**Fournisseur (Q1)** : un simulateur en développement et en test, derrière une interface unique (`IPaymentProvider`, PRD §6). Le vrai agrégateur (Campay, Notch Pay ou CinetPay) s'ajoute quand le user l'aura choisi et aura des clés de test. Le choix du fournisseur par pays et par opérateur est un réglage en base.

## Déroulement

1. Sur l'onglet Crédits (E17), il touche un pack.
2. L'écran de paiement (E18) montre le pack, son prix, les opérateurs du pays (onglets) et le numéro prérempli. Le bouton dit « Payer 2 500 FCFA ».
3. Il appuie. Le service vérifie R1 à R7 et demande l'encaissement au fournisseur.
4. L'écran d'attente dit : « Validez le paiement sur votre téléphone avec votre code secret Mobile Money. » Il montre le montant (R3).
5. Le fournisseur confirme. Le paiement est « confirmé », les crédits arrivent dans le solde (quelques secondes).
6. L'écran montre « 30 crédits ajoutés » et le bouton « Retour aux crédits ».

Variantes :

- 5a. Refus du fournisseur : « Paiement refusé » et « Réessayer » (R13).
- 5b. Aucune réponse en 10 min : « Pas de confirmation » et « Réessayer » ; s'il valide plus tard, les crédits arrivent (R11).
- 3a. Le fournisseur ne répond pas : message d'indisponibilité, rien n'est enregistré (R14).

## Étapes de l'objet

| Étape | Qui | Quand |
|---|---|---|
| demandé (`paid` demandé) | le candidat | à l'appui sur « Payer » |
| confirmé | le fournisseur | message signé, ou état redemandé |
| refusé | le fournisseur, ou nous (montant différent, R9) | |

Le statut montré au candidat se déduit : **en attente** (demandé, moins de 10 min), **expiré** (demandé, plus de 10 min, sans réponse), **confirmé**, **échoué**.

## Pays et langue

- **Varie par pays** (en base) : les opérateurs ouverts et leur fournisseur, la devise et le prix (UC-022), le format du numéro.
- **Varie par langue** : les textes des écrans et le nom des opérateurs restent les mêmes (marques).
- **Ne varie pas** : 10 minutes d'attente ; un crédit acheté n'expire pas.

## Scénarios

**S1 (R2, R3, R8, R12) : recharge réussie**
- Étant donné un compte du Cameroun avec un numéro vérifié et 5 crédits
- Quand il paie le pack Standard (30 crédits, 2 500 FCFA) avec MTN MoMo et que le fournisseur confirme 2 500 XAF
- Alors le paiement est confirmé et le solde passe à 35, avec une ligne « achat » sans échéance

**S2 (R1)** : un compte sans numéro est refusé (`PHONE_NUMBER_REQUIRED`), rien n'est demandé au fournisseur.

**S3 (R2)** : un pack d'un autre pays ou inconnu est refusé (`CREDIT_PACK_NOT_FOUND`).

**S4 (R4)** : un opérateur fermé dans le pays est refusé (`PAYMENT_METHOD_UNAVAILABLE`).

**S5 (R5)** : un numéro payeur au mauvais format est refusé (`PAYER_NUMBER_INVALID`).

**S6 (R6)** : un 2e paiement pendant qu'un autre attend (moins de 10 min) est refusé (`PAYMENT_ALREADY_PENDING`) ; après 10 min, il est permis.

**S7 (R7)** : le même envoi rejoué renvoie le même paiement ; la même clé avec un autre pack est refusée (`IDEMPOTENCY_KEY_REUSED`).

**S8 (R9)** : une confirmation d'un autre montant donne « échoué » et aucun crédit.

**S9 (R10)** : la confirmation reçue deux fois ne crédite qu'une fois.

**S10 (R11)** : sans réponse, le paiement est « en attente », puis « expiré » après 10 min ; une confirmation à 12 min le confirme et crédite.

**S11 (R13)** : un refus du fournisseur donne « échoué », aucun crédit.

**S12 (R8)** : un message de webhook mal signé est refusé, rien ne change.

**S13 (R14)** : fournisseur indisponible au lancement : 503 `PAYMENT_UNAVAILABLE`, aucun paiement enregistré.

**S15 (R15)** : cinq comptes ont demandé un paiement au même numéro dans l'heure ; la demande d'un sixième compte est refusée (429 `PAYER_NUMBER_LIMIT_REACHED`), rien n'est enregistré et le téléphone ne sonne pas.

**S14 (R8)** : sans webhook, l'état redemandé au fournisseur confirme le paiement.

## Hors périmètre

- Le paiement par carte (`PAY-01`, autre cas d'usage).
- Le vrai agrégateur (Q1), la réconciliation quotidienne et les remboursements manuels (Admin).
- Le bonus de parrainage à la première recharge (`PAY-04`, Referral) : l'événement `billing.payment_confirmed` le permettra.
- La liste des paiements passés (l'historique des crédits montre l'achat).

## Questions ouvertes

| Question | Recommandation | Réponse du user |
|---|---|---|
| Q1. Quel fournisseur brancher ? | Simulateur en dev et test, le vrai agrégateur dans un 2e temps | Comme recommandé (2026-12-21) |
| Q2. Quel numéro paie ? | Prérempli avec celui du compte, modifiable | Comme recommandé (2026-12-21) |
| Q3. Combien de temps « en attente » ? | 10 min, puis l'état est redemandé au fournisseur ; une confirmation tardive crédite | Comme recommandé (2026-12-21) |
| Q4. Quels opérateurs au Cameroun ? | MTN MoMo et Orange Money | Comme recommandé (2026-12-21) |

---

# Partie 2 : conception

**Statut** : écrite par la session principale (pas d'agent, demande du user).

## Agrégats

- **`Payment`** (racine, nouveau, `Domain/Billing/Payments`) : un achat de pack.
  - `Payment.Request(ids, userId, pack, method, provider, idempotencyKey, now)` : fige le pack (`PackId`, `Credits`, `AmountMinor`, `Currency`, R3) et enregistre l'intention `paid`.
  - `StartedAt(providerRef)` : la référence rendue par le fournisseur.
  - `Settle(outcome, now, completedBy)` : termine l'intention une seule fois (R10). Confirmé et montant égal : étape `confirmed`, événement `PaymentConfirmed`. Montant ou devise différents (R9) ou refus (R13) : étape `rejected`. Déjà terminé : rien (`IsSettled: false`).
  - `PaymentPolicy.PendingFor = 10 min` (R11), la même partout.
- **`CreditAccount`** (existant) : `Purchase(entryId, credits, paymentId, now)` ajoute un mouvement `purchase` de `+credits`, sans échéance (R12), avec `SourceId = paymentId`.

Une transaction, un agrégat : le paiement est confirmé dans une commande, les crédits sont ajoutés par une autre, déclenchée par l'événement (outbox). Les crédits arrivent donc quelques secondes après la confirmation.

## Tables

| Table | Colonnes | Nombre | Clés, index, contraintes |
|---|---|---|---|
| `payment_methods` (réglage par pays) | `country_code char(2)`, `method text`, `provider text`, `position smallint` | 4 | PK `(country_code, method)` ; unique `(country_code, position)` ; FK `billing_countries` ; `CHECK (method IN ('mtn_momo','orange_money'))` ; seed CM : `mtn_momo` 1, `orange_money` 2, fournisseur `simulator` |
| `payments` | `id`, `user_id`, `pack_id`, `credits integer`, `amount_minor bigint`, `currency char(3)`, `version integer` | 7 | PK `id` ; unique `(user_id, id)` ; FK `users` (cascade), FK `credit_packs` ; `CHECK (credits > 0)`, `CHECK (amount_minor > 0)` |
| `payment_states` (intentions) | `id`, `user_id`, `payment_id`, `step`, `requested_at` | 5 | PK `id` ; unique `(user_id, id)` ; FK `(user_id, payment_id)` ; index `(user_id, requested_at DESC)` (R6) ; `CHECK (step IN ('paid'))` |
| `payment_collections` (détail 1-1 de l'intention) | `state_id`, `user_id`, `provider`, `method`, `provider_ref`, `idempotency_key` | 6 | PK `state_id` ; FK `(user_id, state_id)` vers `payment_states` ; unique `(user_id, idempotency_key)` (R7) ; unique `(provider, provider_ref)` |
| `payment_completed_steps` | `state_id`, `user_id`, `payment_id`, `step`, `outcome`, `completed_by`, `completed_at` | 7 | PK `state_id` (R10 en base) ; FK `(user_id, state_id)` et `(user_id, payment_id)` ; `CHECK (outcome IN ('confirmed','rejected'))` |
| `credit_entries` (existante) | `kind` accepte `purchase` | 7 | + unique partiel `(source_id) WHERE kind = 'purchase'` (R10, second filet) |

- Le numéro qui paie n'est **pas stocké** : il part au fournisseur et c'est tout (données minimales).
- Le corps brut des webhooks n'est pas stocké pour l'instant (le simulateur n'en a pas besoin) : à décider avec le vrai fournisseur.

Migration `Payments` : 4 tables nouvelles, une contrainte élargie, un index, le seed des 2 opérateurs du Cameroun. Rien de détruit.

## Contrat

Toutes les routes `/me/*` : `RequireAuthorization`, en-tête CSRF sur les écritures.

**`GET /api/v1/me/payment-methods`** → 200 `{ "methods": ["mtn_momo", "orange_money"] }` (pays du compte, ordre `position` ; liste vide si rien n'est ouvert).

**`POST /api/v1/me/payments`**, en-tête **`Idempotency-Key`** obligatoire (1 à 64 caractères `[A-Za-z0-9_-]`), limiteur `payment-user` (10 par heure et par compte).

- Corps : `{ "packId": "…", "method": "mtn_momo", "payerNationalNumber": "612345678" }`.
- 201 `PaymentReadModel` (et `Location: /api/v1/me/payments/{id}`) ; un rejeu (R7) renvoie 201 et le même corps.
- Refus : 400 (corps, clé absente `IDEMPOTENCY_KEY_REQUIRED`), 404 `CREDIT_PACK_NOT_FOUND`, 409 `PAYMENT_ALREADY_PENDING` / `IDEMPOTENCY_KEY_REUSED`, 422 `PHONE_NUMBER_REQUIRED` / `PAYMENT_METHOD_UNAVAILABLE` / `PAYER_NUMBER_INVALID`, 429 (limiteur du compte, ou `PAYER_NUMBER_LIMIT_REACHED`, R15), 503 `PAYMENT_UNAVAILABLE`.

**`GET /api/v1/me/payments/{id}`** → 200 `PaymentReadModel`, 404 si absent ou à un autre compte.

```json
{ "id": "…", "status": "pending", "method": "mtn_momo", "credits": 30, "amountMinor": 2500, "currency": "XAF",
  "requestedAt": "…", "expiresAt": "…" }
```

`status` : `pending` | `expired` | `confirmed` | `failed`, déduit à la lecture (R11).

**`POST /api/v1/webhooks/payments/{provider}`** : anonyme, sans en-tête CSRF, limiteur par IP. L'adaptateur du fournisseur vérifie la signature et lit `(paymentId, outcome, amountMinor, currency)`. 200 ; 401 `PAYMENT_WEBHOOK_INVALID` (signature) ; 404 (fournisseur ou paiement inconnu). Le fournisseur du message doit être celui du paiement.

## Ports externes

`Application/Billing/Ports/IPaymentProvider` :

- `Name` (`simulator`, plus tard `campay`…) ;
- `RequestCollection(PaymentCollectionRequest, ct)` → `providerRef` ; lève `PaymentUnavailable` (503) ;
- `GetOutcome(paymentId, providerRef, ct)` → `PaymentOutcome?` (null : en attente) ;
- `ReadNotification(headers, body)` → `PaymentNotification` ; lève `PaymentWebhookInvalid`.

`IPaymentProviders.Find(name)` : le routeur (PRD §6). Le fournisseur vient de `payment_methods` ; un fournisseur non enregistré donne `PAYMENT_UNAVAILABLE`.

**`SimulatedPaymentProvider`** (`Infrastructure/Billing/Providers`), enregistré **seulement en Development et Test** (comme le faux Google) : il garde ses encaissements en mémoire et confirme le montant demandé au bout de quelques secondes. Le numéro payeur choisit le scénario : se termine par `0000` → refus ; `9999` → jamais de réponse ; `1111` → indisponible au lancement. Ses webhooks sont signés HMAC-SHA256 (`X-Simulator-Signature`) avec `Billing:Simulator:WebhookSecret` ; sans secret, il refuse tout webhook. En production, le seed `simulator` ne trouve aucun fournisseur : 503, jamais un faux crédit.

## Tâche de fond

- **Relance de l'état** (R8, R11, Q3) : `PaymentReconciliationService` (`BackgroundService`) appelle `PaymentReconciler.RunOnce` toutes les `Billing:Payments:PollIntervalSeconds` (15 s ; 3 s en Development). Il lit au plus 20 paiements sans étape terminée, demandés entre 24 h et `PollAfterSeconds` (30 s ; 3 s en Development) plus tôt, redemande l'état au fournisseur et envoie `SettlePaymentCommand` pour chaque réponse.
- **Crédits** : l'outbox livre `billing.payment_confirmed` au consommateur `billing.credit_purchase` → `PurchaseCreditsCommand`. `processed_events` et l'index unique partiel protègent R10.

## Lectures

- `GetMyPaymentMethods` : pays par `GetMeQuery`, puis `payment_methods` (une table, LINQ).
- `GetMyPayment` : SQL pur (`payments`, `payment_states`, `payment_collections`, `payment_completed_steps`), filtré par `user_id` dans chaque jointure ; le statut se déduit de l'issue et de `requested_at + 10 min`.

## Événements

| Fait | Type | Contenu | Qui réagit |
|---|---|---|---|
| `PaymentConfirmed` | `billing.payment_confirmed` | `PaymentId`, `UserId`, `Credits`, `OccurredAt` | `Billing` : `WhenPaymentConfirmed` → `PurchaseCredits` ; plus tard `Referral` (première recharge) |

## Front

- `modules/candidate/credits` : gateway `listMyPaymentMethods`, `startPayment` (thunk `StartPaymentAsync`, `Idempotency-Key` gardée pour les renvois), `getMyPayment` (RTK Query, tag `Payments`, relue toutes les 3 s tant que `pending`).
- E17 : chaque carte de pack devient un lien vers E18 ; « Recharger » mène au pack mis en avant.
- E18 `/app/credits/pay/:packId` : résumé du pack, opérateurs en onglets, numéro prérempli (`InputGroup` avec l'indicatif), bouton « Payer 2 500 FCFA ». Compte sans numéro : message et lien vers l'ajout du numéro (UC-012).
- Attente `/app/credits/payments/:paymentId` : illustration, consigne « validez sur votre téléphone », montant ; puis confirmé (solde relu), échoué ou expiré (« Réessayer »).
- Textes FR et EN `pages.credits.payment.*` ; erreurs `credits.errors.<CODE>`.

## Pas d'écriture (TDD)

1. Domaine : `Payment.Request` (montant figé), `Settle` (confirmé, montant différent, refus, une seule fois), `CreditAccount.Purchase` (sans échéance, source).
2. Handlers avec fakes : `StartPayment` (R1 à R7, R14), `SettlePayment` (R9, R10), `PurchaseCredits`.
3. Persistance : tables, contraintes, rejeu de clé, unicité de l'issue, seed (intégration). Migration relue.
4. E2E HTTP : S1 de bout en bout (webhook puis relais), S6, S7, S8, S9, S10, S12, S13, S14 (relance), 404 d'un autre compte, 401.
5. Front : factory, thunk, hook d'attente.

## Questions techniques (décidées par la session, à confirmer)

| # | Question | Décision |
|---|---|---|
| T1 | Crédits dans la transaction de la confirmation, ou par événement ? | Par événement (une transaction, un agrégat) ; quelques secondes de délai, le front relit le solde. |
| T2 | Où vit la relance de l'état ? | Dans l'API (`BackgroundService`), comme le relais d'outbox, en attendant `CvIa.Worker`. |
| T3 | Audit `backend-security` sans agent | Fait par la session principale à l'étape 6, comme UC-020 et UC-022. |

# Partie 3 : réalisation

## Écart à la conception

- Le simulateur et ses réglages sont dans `Infrastructure/Billing/Payments` et non `Providers`, avec `PaymentOptions` (section `Billing:Payments` : `EnableSimulator`, `SimulatorWebhookSecret`, `SimulatorApproveAfterSeconds`, `PollIntervalSeconds`, `PollAfterSeconds`, `PollWindowHours`, `PollBatchSize`). Le secret n'est pas sous `Billing:Simulator`. `PaymentOptionsValidator` refuse le simulateur hors Development et Test, et refuse un secret de moins de 32 caractères.
- En Development, aucun secret de webhook n'est commité : tout webhook est refusé, et c'est la relance de l'état (toutes les 3 s) qui confirme le paiement.
- Index ajouté : `ix_payment_states_requested`, pour la relance (tous comptes, par date).
- `completed_by` vaut `webhook:<fournisseur>` ou `poll:<fournisseur>`.
- Webhook : corps limité à 16 Ko ; fournisseur inconnu → 404 `PAYMENT_NOT_FOUND`. La route est absente de l'OpenAPI (`ExcludeFromDescription`) : le front ne l'appelle pas.
- `Idempotency-Key` absente ou mal formée : 400 `IDEMPOTENCY_KEY_REQUIRED`, vérifiée dans l'endpoint (`IdempotencyKeys`) après la validation du corps.

## Lecture (`EXPLAIN`, PostgreSQL 17, base locale)

| Requête | Plan | Tampons |
|---|---|---|
| `GetMyPayment` (4 tables) | `Index Scan using pk_payments`, puis `ux_payment_states_payment_step`, `ux_payment_collections_user_key`, `pk_payment_completed_steps` | 2 |
| `GetMyPaymentMethods` | `Index Scan using ux_payment_methods_country_position`, sans tri | 2 |
| R6 `HasPendingSince` | `Index Scan using ix_payment_states_user_requested` + `Nested Loop Anti Join` sur `pk_payment_completed_steps` | 2 |

## Audit sécurité (session principale, T3)

Vérifié :

- **Propriété** : `GET /me/payments/{id}` filtre `user_id` dans chaque table (404 pour un autre compte, testé). Le compte vient toujours du jeton.
- **Prix** : le pack est relu en base et doit être du pays du compte ; le prix est figé dans `payments` (UC-022 m1, m2). Un numéro vérifié est exigé (m4).
- **Webhook** :
  - anonyme et sans CSRF, mais signé : HMAC-SHA256 comparé en temps constant, refusé sans secret ;
  - montant et devise comparés au prix figé (R9) ; le fournisseur doit être celui du paiement ;
  - un rejeu ne change rien (une seule fin, clé `state_id`) ;
  - le corps est limité et un limiteur par IP est posé.
- **Crédits** : un seul chemin, `PaymentConfirmed` → `PurchaseCredits`. Il est idempotent : `processed_events` plus l'index unique partiel `ux_credit_entries_purchase_source`.
- **Simulateur** : refusé hors Development et Test au démarrage. En production, le seed `simulator` ne trouve aucun fournisseur et répond 503 (jamais de faux crédit).
- **Données personnelles** : le numéro payeur n'est ni stocké en clair ni journalisé ; R15 garde son empreinte à clé secrète environ une heure (`payer_requests`) (`StartPaymentCommand.ToString` masqué, le dispatcher ne journalise que le nom).
- **SQL** : requêtes interpolées, donc paramétrées.

**0 critique, 0 important** avec le simulateur. Points notés :

| Réf. | Quand | Quoi |
|---|---|---|
| I1 | **corrigé le 2026-12-21** (paiement enregistré, puis encaissement hors transaction, puis lancement enregistré dans `payment_launches`) | l'appel au fournisseur se fait dans la transaction, avant l'enregistrement : si l'enregistrement échoue après un encaissement lancé (course sur la clé), le fournisseur encaisse un paiement que nous ne connaissons pas. Il faudra enregistrer le paiement d'abord, puis lancer l'encaissement, ou rattacher un webhook orphelin. L'appel garde aussi une connexion à la base pendant l'appel réseau. |
| m1 | **corrigé le 2026-12-27** (verrou par compte) | R6 : deux lancements simultanés avec deux clés différentes peuvent passer tous les deux (pas de verrou par compte) ; ce sont deux paiements réels du même compte |
| m2 | avant la bêta | limiteurs `payment-user` et `webhook-ip` en mémoire, par instance (à passer sur Redis avec plusieurs instances) |
| m3 | agrégateur réel | la signature du simulateur n'a pas d'horodatage : un rejeu est sans effet (une seule fin), mais l'agrégateur réel devra être vérifié selon sa propre doc |
| m4 | avant la bêta | le simulateur garde ses encaissements en mémoire : après un redémarrage, un paiement en cours n'a plus de réponse et finit « expiré » (dev seulement) |
| m5 | avant tout déploiement | une instance d'une version antérieure, sur la même base, prend dans l'outbox des types d'événements qu'elle ne connaît pas et use leurs tentatives (vu en local : l'ancienne API sur 5180 a pris `billing.payment_confirmed`). Déployer en remplaçant toutes les instances, ou faire relâcher un type inconnu sans compter de tentative |

## Front (réalisé)

- `modules/candidate/credits` :
  - ports `CreditsReadGateway` (+ `listMyPaymentMethods`, `getMyPayment`) et `CreditsWriteGateway` (`startPayment`, nouveau) ;
  - adaptateurs `Http*` ; conversions dans `CreditsFactory` (la clé d'idempotence part en en-tête, jamais dans le corps ; un statut inconnu vaut `failed`).
- Lectures RTK Query `getMyPaymentMethods` (tag `PaymentMethods`, gardée 1 h) et `getMyPayment` (tag `Payments`, relue toutes les 3 s tant que `pending`). Écriture `startPaymentAsync`.
- `creditsCacheInvalidations` : un paiement lu `confirmed` fait relire le solde (`Credits`).
- Écrans :
  - E17 : chaque carte de pack mène au paiement ; « Recharger mes crédits » mène au pack mis en avant (absent si la recharge est fermée).
  - E18 `/app/credits/pay/:packId` (`PayPackPageView` + `usePayPackPage`) : opérateurs en onglets ; numéro prérempli sans indicatif, modifiable ; « Payer 2 500 FCFA » dans la barre d'action. Un changement d'opérateur donne une nouvelle clé. Compte sans numéro : lien vers le profil.
  - Attente `/app/credits/payments/:paymentId` (`PaymentStatusPageView` + `usePaymentStatusPage`) : illustration `PhoneApprovalIllustration`, puis reçu, refusé ou sans réponse.
- Textes FR et EN : `pages.credits.payment.*`, nature `purchase` dans l'historique, refus `credits.errors.<CODE>` (`lib/i18n/lang/credits`).
- Écart : « Réessayer » après un échec ramène à l'onglet Crédits (le paiement lu ne porte pas l'id du pack).

## Clôture (2026-12-21)

| Vérification | Résultat |
|---|---|
| Unit `Billing` | 49 / 49 |
| Intégration `PaymentsTablesTests` | 4 / 4 |
| E2E `RechargeByMobileMoneyTests` | rouge (rien n'existait), puis 16 / 16 |
| `OutboxTests` (régression corrigée : `IHostEnvironment` dans le conteneur de test) | 15 / 15 |
| Suite complète `dotnet test --solution CvIa.slnx` | 716 / 716 |
| `dotnet build` | 0 avertissement, 0 erreur |
| `dotnet format --verify-no-changes` | vert |
| Front `npm run check` | lint vert, 93 / 93, build vert |
| Parcours réel en local (API sur 5181, simulateur et relance) | connexion, moyens `mtn_momo`/`orange_money`, paiement 201, `pending` puis `confirmed` en ~8 s ; crédits non arrivés à cause de m5 (ancienne API sur la même base) |

Migration `Payments` relue (cinq tables, contrainte `kind` élargie, index unique partiel, rien de détruit). `CvIa.Api.http` : 3 appels. Données de démo : moyens de paiement du Cameroun par la migration ; simulateur activé dans `appsettings.Development.json`. Pas de test dans un navigateur : aucun outil de navigateur dans cette session.

---

# Fournisseur réel : Notch Pay (2026-12-26)

`NotchPayPaymentProvider` (`notchpay`), derrière `IPaymentProvider`. Essayé contre le bac à sable.

| Étape | Appel | Règle |
|---|---|---|
| Ouverture (`Prepare`) | `POST /payments` | XAF et XOF seulement ; référence, montant et devise de la réponse doivent être les nôtres. Rien n'est débité |
| Référence notée | | écrite en base **avant** que le téléphone sonne ; si elle ne s'écrit pas, rien n'est demandé et le paiement est refusé |
| Débit (`Charge`) | `POST /payments/{trx}` (`cm.mtn`, `cm.orange`) | |
| Ouverture en échec, ou débit refusé (4xx sauf 408 et 429) | | 503, paiement en échec (R14) |
| Débit douteux (coupure, délai, 5xx, 408, 429) | | on garde, la relance lit l'état (R11) |
| État | `GET /payments/{trx}` | `complete` confirme ; `canceled`, `failed`, `rejected`, `abandoned` refusent ; `expired`, `refunded` et le reste ne concluent rien |
| Webhook | en-tête `x-notch-signature` | le corps n'est pas cru : on y prend la référence `trx…`, puis on relit l'état |

**Webhook**, après la signature (fausse : 401) :

| Cas | Réponse |
|---|---|
| état illisible (réseau, délai, erreur autre que 404, corps illisible) | 503, pour qu'il soit renvoyé |
| référence absente (journal), 404, état non final | 200 |
| référence autre que celle enregistrée pour le paiement (journal) | 200, rien ne change |
| paiement inconnu (journal) | 200 |
| `verification.test` **sans signature** : le contrôle que Notch Pay envoie quand on déclare le webhook (vu le 2026-12-27, absent de sa documentation) | 200, rien n'est fait |

**Encaissé sans crédit** (journal `Error`, id du paiement seul ; le support corrige par UC-076) : confirmation d'un paiement déjà refusé, d'un autre montant ou d'une autre devise, ou `complete` au montant illisible.

- En Production, une transaction `sandbox` ne conclut rien.
- La relance tire ses 20 paiements au hasard, pour qu'aucun ne soit affamé, et l'échec de l'un n'arrête pas le tour.
- Les paiements **refusés** sont relus aussi, toutes les 10 minutes (`RefusedPollIntervalMinutes`), pendant 24 heures : si l'opérateur a encaissé quand même, l'alerte part sans attendre de webhook. Rien n'est crédité, le support corrige.
- Une réponse de fournisseur ne termine un paiement que si elle nomme la référence enregistrée. Une référence vide veut dire que c'est nous qui terminons.
- Deux fins simultanées : une seule s'écrit, l'autre est rejouée sur l'état relu et lève l'alerte s'il le faut.
- « Encaissé sans crédit » couvre aussi une confirmation sur une autre référence ou un paiement inconnu. Chaque alerte s'écrit une fois par paiement et par processus.
- Un webhook signé dont la transaction est introuvable est noté : c'est le signe de deux clés venues de deux comptes.
- Aucune route ni contrat du front ne change.

**Audit du 2026-12-27** (demande du user : sécurité et idempotence ; essais réels au bac à sable, rejeux, et `backend-security`). 0 critique, aucun double crédit possible. Corrigé :

- **Double débit** : deux demandes simultanées d'un même compte, avec deux clés, ne se voyaient pas et sollicitaient le payeur deux fois. Elles passent maintenant l'une après l'autre (`IPaymentRepository.WaitForTurn`, verrou PostgreSQL par compte, tenu le temps d'enregistrer la demande, jamais pendant l'appel à Notch Pay). La même demande envoyée deux fois en même temps rend le même paiement, au lieu d'un 409.
- **Crédits perdus** : un paiement confirmé depuis plus de 15 minutes sans crédits (événement abandonné après ses essais) les reçoit de la relance, une seule fois, avec une ligne `Error` au journal. `PurchaseCredits` demandé deux fois n'ajoute rien.
- Un corps illisible sans signature répond 401 et non 500 ; une signature fausse laisse un `Warning` (clé de hachage mal réglée) ; un paiement remboursé chez Notch Pay laisse une ligne `Error`, sans reprise automatique des crédits.
- Écran de paiement : corriger le numéro payeur après une coupure réseau est une nouvelle demande (nouvelle clé), sinon l'ancien numéro restait sollicité sans le dire.
- Voulu (R11) : après 10 minutes sans réponse, le candidat peut payer de nouveau ; s'il valide aussi la première demande, il est débité et crédité deux fois.
- **Téléphone d'un tiers (R15)** : au plus 5 demandes par heure et par numéro payeur, tous comptes confondus (`PayerRequestLimit`). La table `payer_requests` garde l'empreinte HMAC du numéro, jamais le numéro ; un verrou PostgreSQL par numéro fait passer les demandes l'une après l'autre ; la relance efface les lignes de plus d'une heure, toutes les 10 minutes. L'export des données (UC-107) écarte cette table.
- **Relecture `backend-security` de R15 (2026-12-27)** : 0 critique, aucun moyen trouvé de dépasser 5 demandes. Corrigé : l'heure de fin annoncée est arrondie aux 5 minutes suivantes de l'horloge (elle disait à la seconde près quand le numéro avait été sollicité), `PayerPhoneNumber` s'écrit masqué, l'effacement des empreintes passe en dernier dans la relance, la lecture passe par l'index de `payment_states`. À vérifier avec les vraies clés : que Notch Pay ne réponde jamais 4xx **après** avoir fait sonner le téléphone (la demande ne serait pas comptée).
