# UC-005 : Rester connecté (renouveler la session)

**Statut** : partie métier validée (2026-12-20)
**Module** : `Identity`
**Exigence PRD** : PRD §7 (« JWT courts et refresh token »), §10 (« renouveler le jeton d'accès »)
**En tant qu'** utilisateur connecté, **je veux** que ma session se renouvelle sans rien faire, **pour** ne pas ressaisir un code OTP à chaque ouverture de l'application.
**Coût en crédits** : 0
**Périmètre critique** : oui (authentification, jetons)

---

# Partie 1 : métier (`usecase-writer`)

## Avant et après

- **Avant** : l'utilisateur s'est connecté sur ce téléphone (UC-003 ou UC-004). Son accès court (15 minutes) arrive à échéance ou est échu.
- **Après, si tout va bien** : la session est prolongée de 30 jours sans que l'utilisateur le voie, et un nouvel accès court de 15 minutes est donné. L'action en cours continue.
- **Après, en cas de refus** : l'utilisateur est renvoyé vers l'écran de connexion. Ses brouillons enregistrés sur le téléphone sont gardés. Aucune donnée ni aucun crédit ne change.

## Règles

| # | Règle (refus d'abord) | Exemple | Source |
|---|---|---|---|
| R1 | Une session terminée (déconnexion, sécurité) ne se renouvelle plus. | Après une déconnexion, l'ancienne session est refusée. | PRD §7 ; décision 2026-12-20 |
| R2 | Une session expire 30 jours après son dernier renouvellement (30 jours glissants). Chaque renouvellement repart pour 30 jours. | Dernier renouvellement le 1er mars à 10 h 00 : accepté le 31 mars à 9 h 59, refusé le 31 mars à 10 h 00. | décision du user 2026-12-20 |
| R3 | L'accès court dure 15 minutes. Passé ce délai, il ne donne plus accès et l'application renouvelle la session. | Accès donné à 10 h 00 : valable à 10 h 14 min 59 s, refusé à 10 h 15 min 00 s. | PRD §7 ; décision du user 2026-12-20 |
| R4 | Un renouvellement ne sert qu'une fois. S'il est rejoué plus tard, c'est le signe d'un vol : toutes les sessions issues de cette connexion sont terminées. | Un renouvellement déjà utilisé revient le lendemain : l'utilisateur doit se reconnecter sur ce téléphone. | décision 2026-12-20 (sécurité) |
| R5 | Deux renouvellements envoyés en même temps par le même téléphone ne déconnectent pas l'utilisateur. | Deux écrans qui renouvellent à la même seconde : l'utilisateur reste connecté. | décision 2026-12-20 |
| R6 | Un réseau coupé ne déconnecte pas : l'application reste consultable hors ligne et renouvelle la session au retour du réseau, si les 30 jours ne sont pas dépassés. | Trajet sans réseau : les CV restent consultables ; la session se renouvelle au retour. | PRD §7 (PWA hors ligne) |
| R7 | Chaque téléphone a sa propre session. Le nombre de téléphones connectés n'est pas limité. Se connecter sur un second téléphone ne déconnecte pas le premier. | Connexion sur un téléphone, puis sur une tablette : les deux restent connectés. | décision 2026-12-20 |
| R8 | Le renouvellement ne modifie ni le compte, ni le solde, ni les CV. | Renouvellement pendant une génération : la génération continue. | PRD §7 |

## Ce que l'écran dit en cas de refus

| Cas | Pourquoi | Quoi faire ensuite |
|---|---|---|
| Session expirée (R2) | l'application n'a pas été utilisée depuis plus de 30 jours | se reconnecter ; les brouillons sont gardés |
| Session terminée ailleurs ou par sécurité (R1, R4) | la session a été fermée | se reconnecter ; si ce n'est pas l'utilisateur qui l'a fermée, il est invité à se reconnecter pour protéger son compte |
| Réseau coupé (R6) | aucun refus : l'application indique qu'elle est hors ligne | continuer à consulter ; les actions qui demandent le réseau attendent son retour |

## Déroulement

1. L'application constate que l'accès court est échu ou va l'être (R3).
2. Elle demande un renouvellement (R5, R6).
3. Le service vérifie que la session existe, n'est ni terminée ni expirée, et que le renouvellement n'a pas déjà servi (R1, R2, R4).
4. La session repart pour 30 jours, un nouvel accès court est donné, et l'action en cours reprend (R8). Sinon, retour à la connexion.

## Étapes de l'objet

| Étape | Demandée par | Confirmée par | Possible depuis | Informations à garder |
|---|---|---|---|---|
| Session ouverte | utilisateur (UC-003, UC-004) | service | aucune | compte, téléphone, date, échéance (30 jours) |
| Session renouvelée | application | service | ouverte, non expirée | nouvelle échéance, renouvellement précédent marqué utilisé |
| Session expirée | temps (30 jours sans renouvellement) | service | ouverte | aucune |
| Session terminée | utilisateur (UC-006), sécurité (R4), suppression du compte (UC-010) | service | ouverte | date, motif |

## Pays et langue

Sans objet. Les durées sont les mêmes partout.

## Scénarios

**S1 (R3, R8) : renouvellement invisible**
- Étant donné un utilisateur connecté dont l'accès court a 15 minutes
- Quand il ouvre la liste de ses CV
- Alors la session est renouvelée et la liste s'affiche sans demande de connexion

**S2 (R3) : accès court juste avant l'échéance**
- Étant donné un accès court donné à 10 h 00
- Quand l'utilisateur ouvre la liste de ses CV à 10 h 14 min 59 s
- Alors la liste s'affiche sans renouvellement

**S3 (R2) : juste avant 30 jours**
- Étant donné un dernier renouvellement le 1er mars à 10 h 00
- Quand l'utilisateur ouvre l'application le 31 mars à 9 h 59
- Alors la session est renouvelée jusqu'au 30 avril à 9 h 59

**S4 (R2) : à 30 jours**
- Étant donné un dernier renouvellement le 1er mars à 10 h 00
- Quand l'utilisateur ouvre l'application le 31 mars à 10 h 00
- Alors il arrive sur l'écran de connexion et ses brouillons sont toujours là

**S5 (R1) : session terminée**
- Étant donné une session fermée par une déconnexion
- Quand un renouvellement est demandé pour elle
- Alors il est refusé

**S6 (R4) : rejeu**
- Étant donné un renouvellement déjà utilisé il y a une heure
- Quand il est présenté de nouveau
- Alors il est refusé et toutes les sessions issues de cette connexion sont terminées

**S7 (R5) : deux renouvellements simultanés**
- Étant donné un utilisateur connecté
- Quand deux renouvellements partent du même téléphone à la même seconde
- Alors l'utilisateur reste connecté

**S8 (R6) : réseau coupé**
- Étant donné un utilisateur connecté sans réseau
- Quand son accès court échoit
- Alors il n'est pas déconnecté et peut consulter ses CV

**S9 (R7) : deux téléphones**
- Étant donné un utilisateur connecté sur un téléphone
- Quand il se connecte sur une tablette
- Alors les deux restent connectés et se renouvellent chacun de son côté

## Hors périmètre

- Voir la liste de ses sessions et fermer celles des autres téléphones : absent du PRD.
- Une durée totale maximale de session, quel que soit l'usage : non demandée au MVP.
- La déconnexion volontaire (UC-006).

## Questions ouvertes

| Question | Recommandation | Réponse du user |
|---|---|---|
| Combien de temps reste-t-on connecté sans ouvrir l'application ? | 30 jours glissants ; accès court de 15 minutes. | Décision du user (2026-12-20) : 30 jours glissants, accès court de 15 minutes |
| Nombre de téléphones connectés en même temps : illimité ? | Illimité au MVP. | Recommandation retenue par défaut (2026-12-20), à revoir si besoin |

---

# Partie 2 : conception (`backend-architecture`)

**Statut** : conception proposée le 2026-12-20, en attente de l'accord du user. Le commun est dans `docs/use-cases/UC-001-006-identity-conception-commune.md`. Lot de construction : **4** (avec UC-006).

## Agrégat

`Session` : une session par connexion (donc par téléphone, R7), **famille** de ses refresh tokens. Pas de colonne `status` : les étapes `opened`, `renewed`, `logged_out` et `revoked` vont dans `session_states` (intention) et `session_completed_steps` (issue), écrites dans la même transaction. Le statut se déduit : terminée si une étape `logged_out` ou `revoked` est confirmée ; expirée si l'échéance du **dernier** jeton est passée ; ouverte sinon.

| Étape | Demandée par | Possible depuis | Effet |
|---|---|---|---|
| `opened` | UC-003, UC-004 | aucune | premier jeton, échéance `now + 30 j` |
| `renewed` | front (`POST /auth/session/refresh`) | ouverte, non expirée | nouveau jeton, échéance `now + 30 j` ; l'ancien devient « précédent » |
| `revoked` | système (rejeu, R4) | ouverte | session terminée |
| `logged_out` | utilisateur (UC-006) | ouverte ou expirée | session terminée |

`Session.Renew(presentedHash, …)` :

| Règle | Place | Erreur (401, cookies effacés) |
|---|---|---|
| R1 | session déjà `logged_out` ou `revoked` | `SESSION_ENDED` |
| R2 | jeton présenté = dernier jeton et `now >= expires_at` (accepté à 29 j 23 h 59, refusé à 30 j) ; sinon nouvelle échéance `now + 30 j` | `SESSION_EXPIRED` |
| R3 | `Jwt:AccessTokenMinutes = 15` ; JWT validé avec `ClockSkew` de 30 s (existant) | 401 du schéma JWT sur les autres routes |
| R4 | jeton présenté déjà remplacé, hors du cas R5 → étape `revoked` **enregistrée** (`IRecordedRefusal`), puis refus. Journal d'avertissement (id de session, jamais le jeton) | `SESSION_REVOKED` |
| R5 | jeton présenté = **jeton précédent** et dernier jeton émis il y a moins de 60 s (option `Identity:Session:PreviousTokenGraceSeconds`) → renouvellement normal. Deux renouvellements qui partent en même temps : le second perd sur la `version` (409) et le front le relance une fois, ce qui retombe dans ce cas. Le front sérialise aussi ses renouvellements entre onglets (`navigator.locks`) | 409 `CONCURRENCY_CONFLICT` (à relancer) |
| R6 | front : hors ligne, aucun appel ; au retour du réseau, un renouvellement. Une réponse perdue puis renvoyée dans les 60 s retombe dans R5 | |
| R7 | une session par connexion, aucune limite de nombre ; un renouvellement ne touche que sa session | |
| R8 | `RenewSession` ne modifie que la `Session` | |

Jeton inconnu ou cookie absent : `SESSION_INVALID` (401).

## Tables

`sessions` (3), `session_states` (5), `session_completed_steps` (6), `session_refresh_tokens` (6), créées au lot 3. Un renouvellement écrit une intention, une issue et un jeton (`token_hash` = SHA-256 de 32 octets aléatoires, `UNIQUE`), et incrémente `sessions.version`. Aucune migration dans ce lot.

## Contrat

`POST /api/v1/auth/session/refresh` : `AllowAnonymous` (l'accès court est échu par définition ; la preuve est le cookie `cvia_rt`, qui n'est envoyé qu'à `/api/v1/auth/session`), limiteur `auth-ip`, en-tête `X-CvIa-Request: 1` requis.

- `Request` : aucun corps. Le jeton vient **uniquement** du cookie `cvia_rt`, jamais du corps ni d'un en-tête. L'id de la nouvelle étape est généré par le backend.
- `Response` 200 (`SessionRenewedResponse`) : `{ accessTokenExpiresAt }`. `Set-Cookie` : `cvia_at` (15 min) et `cvia_rt` (30 jours, nouvelle valeur).
- Sur tout 401 de cette route : `Set-Cookie` qui efface `cvia_at` et `cvia_rt` (filtre de l'endpoint).
- `Idempotency-Key` : non (R5 est traité par la grâce du jeton précédent).
- Erreurs : 401 (`SESSION_INVALID`, `SESSION_EXPIRED`, `SESSION_ENDED`, `SESSION_REVOKED`), 403 `CSRF_HEADER_MISSING`, 409 `CONCURRENCY_CONFLICT`, 429 (limiteur `session` : 10 par minute et par jeton, 300 par minute et par IP, indépendant de `auth-ip`). Sans cookie `cvia_rt`, 401 `SESSION_INVALID` sans toucher la base (audit I1).

## Crédits

Sans objet.

## Tâche de fond

Sans objet.

## Ports externes

| Port | Adapter prévu | En cas de panne |
|---|---|---|
| `IRefreshTokenGenerator` | `RandomRefreshTokenGenerator` | sans objet |
| `IAccessTokenIssuer` | `JwtAccessTokenIssuer` | sans objet |

## Lectures

Aucune (le repository charge la session par `token_hash` puis ses deux derniers jetons ; index dans la conception commune §10).

## Événements

Aucun : une session renouvelée ou révoquée n'intéresse aucun autre module. La révocation pour rejeu est journalisée (avertissement de sécurité).

## Pas d'écriture

1. `Session.Renew` : tests unitaires R1, R2 (bornes de S3 et S4), R4 (S6), R5 (jeton précédent à 59 s et à 61 s), R7.
2. `ISessionRepository.FindByRefreshTokenHash` + chargement des deux derniers jetons : test d'intégration ; `version` en conflit pour deux renouvellements simultanés.
3. `RenewSessionHandler` avec fakes.
4. Endpoint + effacement des cookies sur 401 : E2E S1 (cookies reposés, ancien jeton refusé ensuite), S5, S6 (rejeu → 401 et session terminée pour le nouveau jeton aussi), S9 (deux sessions indépendantes).

## Questions techniques

Voir la conception commune §15 : Q9 (grâce de 60 s), Q12 (accès court valable 15 min après une révocation).
