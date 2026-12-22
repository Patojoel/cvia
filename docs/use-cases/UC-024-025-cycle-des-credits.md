# UC-024 et UC-025 : le cycle des crédits

> UC-024 : expirer les crédits offerts après 90 jours (tâche du système).
> UC-025 : réserver, débiter et rendre les crédits d'une tâche IA (mécanisme seul, sans route).
>
> Mode light, sans agents. Décisions du user le 2026-12-21 : « Offerts d'abord, mécanisme seul ».

---

# Partie 1 : métier

## Avant et après

- **UC-024** : avant, des crédits offerts échus comptaient encore dans le solde (UC-020 T3). Après, ce qui reste d'un lot offert à son échéance sort du solde, avec une ligne « Crédits offerts expirés » dans l'historique.
- **UC-025** : avant, rien ne permettait de payer une tâche. Après, une tâche IA pourra réserver des crédits à son lancement, les débiter à son succès et les rendre à son échec (PRD R8, PAY-03). Aucune route ne l'expose encore : le premier cas d'usage IA s'en servira.

## Règles

| # | Règle | Exemple |
|---|---|---|
| R1 | Les crédits **offerts** se dépensent en premier. | 5 offerts + 30 achetés, une tâche à 2 : il reste 3 offerts et 30 achetés. |
| R2 | À l'échéance d'un lot offert (90 jours), seul **ce qui reste** de ce lot expire, jamais des crédits achetés. | 5 offerts dont 3 dépensés : 2 expirent. |
| R3 | Un lot plus récent encore valide est protégé : on n'expire que la part offerte qui dépasse les lots encore valides. | 5 offerts au jour 0, 5 au jour 60, 4 offerts restants au jour 90 : 0 expire (les 4 appartiennent au lot du jour 60). |
| R4 | Chaque lot échu est traité **une fois**, même s'il ne reste rien (ligne d'expiration à 0, cachée dans l'historique). | Rejouer la tâche ne retire rien de plus. |
| R5 | Réserver exige un solde suffisant, sinon `INSUFFICIENT_CREDITS` (422). Le solde n'est jamais négatif. | Solde 1, tâche à 2 : refus. |
| R6 | Une réservation se termine une seule fois : débitée **ou** rendue. Rejouer la même fin ne change rien ; une autre fin est un conflit (`CREDIT_RESERVATION_COMPLETED`). | Rendre une réservation déjà débitée : 409. |
| R7 | Rendre une réservation remet d'abord la part offerte, dans la limite de ce que les lots offerts encore valides peuvent porter ; ce qui a expiré entre-temps devient une ligne d'expiration. | Réservé 2 offerts, le lot a expiré pendant la tâche : 2 rendus puis 2 expirés. |
| R8 | Une réservation est unique par tâche (`source_id`) : la même tâche ne réserve pas deux fois. | Rejeu du lancement : même réservation. |

## Scénarios

- S1 (UC-024) : un compte avec 5 offerts non dépensés, 90 jours plus tard : solde 0, ligne « expirés » de -5.
- S2 : un compte qui a acheté 30 crédits : seuls les offerts restants expirent, les 30 restent.
- S3 : la tâche tourne deux fois : rien de plus n'expire.
- S4 (UC-025) : réserver 2 sur 5 offerts, puis débiter : solde 3, ligne « débit » de -2.
- S5 : réserver puis rendre : solde inchangé, ligne « remboursement » de +2.
- S6 : solde insuffisant : `INSUFFICIENT_CREDITS`, rien n'est écrit.

## Hors périmètre

- La route qui lance une tâche IA (premier cas d'usage IA).
- Prévenir l'utilisateur avant l'échéance (le front affiche un rappel discret, voir Front).

---

# Partie 2 : conception

## Agrégat

`CreditAccount` (module `Billing`) porte désormais `Offered` (la part offerte du solde disponible) et les réservations : `Reserve`, `Debit`, `Refund`, `ExpireWelcomeBonus`. Chaque mouvement est une ligne du grand livre `credit_entries` (insertion seule). Nouveaux genres : `expiry`, `debit`, `refund`.

## Tables

| Table | Colonnes | Rôle |
|---|---|---|
| `credit_balances` | + `offered` (CHECK `0 <= offered <= available`) | cache du solde et de sa part offerte |
| `credit_entries` | CHECK `kind` élargi à 5 genres ; `amount <> 0 OR kind = 'expiry'` | grand livre |
| `credit_reservations` | 7 (id, user_id, source_id, credits, offered_credits, reserved_at, version) ; UNIQUE `(user_id, source_id)` | intention : la réservation |
| `credit_reservation_completed_steps` | fin unique (`debited` ou `refunded`) | étape terminée ; le statut se déduit |

Index : `ux_credit_entries_kind_source (kind, source_id) WHERE source_id IS NOT NULL` (une expiration par lot, un débit et un remboursement par réservation, un achat par paiement) ; `ix_credit_entries_welcome_expires` (lots offerts par échéance, pour la tâche).

## Commandes

`ExpireWelcomeBonus`, `ReserveCredits`, `DebitReservedCredits`, `RefundReservedCredits`, toutes rejouées une fois sur conflit de version (`IRetriedOnConcurrencyConflict`). Aucune route.

## Tâche de fond

`WelcomeBonusExpiryService` (toutes les `Billing:Expiry:IntervalMinutes`, 60 par défaut) : lit au plus `BatchSize` lots échus et non traités, du plus ancien au plus récent, et envoie `ExpireWelcomeBonus` pour chacun dans sa propre transaction. Un lot en échec est repris au tour suivant.

## Lecture

`GET /me/credits` expose `offered` et masque les lignes à 0.

## Front

- Onglet Crédits : rappel « dont X offerts, valables jusqu'au … » sous le solde (fonction pure `offeredReminder`).
- Historique : icônes et libellés des nouveaux genres (expirés, débit, remboursement).

---

# Partie 3 : réalisation

- Migration `20261221194427_CreditLifecycle` : remplit `offered = LEAST(available, somme des crédits de bienvenue)` pour les comptes existants. Relue ; CA1861 corrigé ; appliquée en local.
- Tests : unitaires du domaine (`CreditLifecycleTests`) et des handlers (`CreditLifecycleHandlersTests`), E2E `Http/CreditLifecycleTests` (6 tests).
- Audit de sécurité (session principale) : 0 critique, 0 important. Le solde négatif est impossible en base (CHECK) ; UC-025 n'a aucune route, rien n'est exposé avant le premier cas d'usage IA. m1 : la tâche lit tous les comptes sans filtre `user_id` (tâche du système, rien ne sort vers un client, comme `PaymentReconciler`).

## Clôture (2026-12-21)

Terminés en mode light. Reste ouvert : brancher UC-025 au premier cas d'usage IA (lancement 202, débit au succès, remboursement à l'échec).
