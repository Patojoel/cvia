# UC-006 : Se déconnecter

**Statut** : partie métier validée (2026-12-20)
**Module** : `Identity`
**Exigence PRD** : aucune explicite. Découle de PRD §7 (refresh token) et §11 E20 (profil).
**En tant qu'** utilisateur connecté, **je veux** me déconnecter de ce téléphone, **pour** que personne d'autre ne puisse utiliser mon compte depuis lui.
**Coût en crédits** : 0
**Périmètre critique** : oui (authentification, données personnelles sur le téléphone)

---

# Partie 1 : métier (`usecase-writer`)

## Avant et après

- **Avant** : l'utilisateur est connecté sur ce téléphone.
- **Après, si tout va bien** : la session de ce téléphone est terminée et ne peut plus se renouveler (UC-005). Les données du compte gardées sur le téléphone sont effacées. L'utilisateur arrive sur l'écran de connexion, dans sa langue.
- **Après, en cas de refus** : aucun refus pour la session. Seul l'avertissement sur les modifications non envoyées peut faire renoncer l'utilisateur.

## Règles

| # | Règle (refus d'abord) | Exemple | Source |
|---|---|---|---|
| R1 | Si des modifications ne sont pas encore envoyées, l'utilisateur est prévenu qu'il va les perdre, et peut renoncer. | Brouillon de CV modifié hors ligne : avertissement avant la déconnexion. | PRD §7 (aucune perte de saisie) ; décision 2026-12-20 |
| R2 | La déconnexion termine la session de ce téléphone seulement. | Déconnexion sur le téléphone : la tablette reste connectée. | décision 2026-12-20 |
| R3 | La déconnexion efface du téléphone les CV, brouillons et informations du compte. La langue choisie est gardée. | Téléphone prêté : la personne suivante ne voit aucun CV. | PRD §7 (données protégées) ; décision 2026-12-20 |
| R4 | La déconnexion aboutit même sans réseau : le téléphone oublie la session tout de suite, et le service la termine au retour du réseau. | Déconnexion hors ligne : écran de connexion immédiat. | décision 2026-12-20 |
| R5 | Une déconnexion répétée ne produit pas d'erreur. | Double appui : une seule déconnexion, aucun message d'erreur. | décision 2026-12-20 |
| R6 | La déconnexion ne touche ni le solde ni les générations en cours. Une génération en cours se termine et son résultat est visible à la reconnexion. | Déconnexion pendant la génération d'un CV adapté : CV disponible à la reconnexion, crédits débités une seule fois. | PRD §5 R8, `PAY-03` |

## Déroulement

1. L'utilisateur demande la déconnexion depuis son profil.
2. Si des modifications attendent l'envoi, il est prévenu et confirme ou renonce (R1).
3. La session de ce téléphone est terminée (R2, R4) et les données locales effacées (R3).
4. L'écran de connexion s'affiche.

## Étapes de l'objet

| Étape | Demandée par | Confirmée par | Possible depuis | Informations à garder |
|---|---|---|---|---|
| Session terminée | utilisateur | service (au retour du réseau si besoin) | ouverte ou expirée | date, motif « déconnexion » |

## Pays et langue

Sans objet. La langue choisie reste active sur l'écran de connexion.

## Scénarios

**S1 (R1) : modification non envoyée, l'utilisateur renonce**
- Étant donné un utilisateur avec une modification de CV non encore envoyée
- Quand il demande la déconnexion
- Alors il est prévenu de la perte, peut renoncer, et reste connecté s'il renonce

**S2 (R2, R3) : déconnexion simple**
- Étant donné un utilisateur connecté sur un téléphone et une tablette
- Quand il se déconnecte sur le téléphone
- Alors le téléphone affiche l'écran de connexion dans sa langue sans aucun CV, et la tablette reste connectée

**S3 (R4) : sans réseau**
- Étant donné un utilisateur connecté sans réseau
- Quand il se déconnecte
- Alors l'écran de connexion s'affiche aussitôt, et l'ancienne session est refusée dès le retour du réseau

**S4 (R5) : double appui**
- Étant donné un utilisateur connecté
- Quand deux déconnexions arrivent pour la même session
- Alors la session est terminée une fois et aucune erreur n'est affichée

**S5 (R6) : génération en cours**
- Étant donné une génération de CV adapté en cours
- Quand l'utilisateur se déconnecte puis se reconnecte
- Alors le CV adapté est disponible et les crédits ont été débités une seule fois

## Hors périmètre

- Se déconnecter de tous les téléphones à la fois : non au MVP.
- La suppression du compte (UC-010).

## Questions ouvertes

| Question | Recommandation | Réponse du user |
|---|---|---|
| Faut-il effacer les données du téléphone à la déconnexion, au risque de perdre un brouillon non envoyé ? | Oui, après avertissement (R1) : un téléphone se prête souvent. | Recommandation retenue par défaut (2026-12-20), à revoir si besoin |
| Faut-il proposer « se déconnecter de tous les appareils » ? | Non au MVP ; à ajouter si un vol de téléphone est signalé par le support. | Recommandation retenue par défaut (2026-12-20), à revoir si besoin |

---

# Partie 2 : conception (`backend-architecture`)

**Statut** : conception proposée le 2026-12-20, en attente de l'accord du user. Le commun est dans `docs/use-cases/UC-001-006-identity-conception-commune.md`. Lot de construction : **4** (avec UC-005).

## Agrégat

`Session.LogOut(stateId, now)` : intention et issue `logged_out` dans la même transaction. Possible depuis une session ouverte **ou expirée**. Sans effet, et sans erreur, si la session est déjà terminée (R5).

| Règle | Place | Détail |
|---|---|---|
| R1 | front | avertissement si des brouillons attendent l'envoi (état local `redux-persist`) |
| R2 | `Session.LogOut` | seule la session du jeton présenté est terminée ; les autres sessions du compte ne sont pas touchées |
| R3 | front | effacement du store persistant et du cache RTK Query, sauf `cvia.uiLanguage` et `cvia.welcomeSeen` |
| R4 | front, puis backend | le front oublie la session tout de suite et garde un drapeau « déconnexion à envoyer » ; `DELETE /auth/session` part au retour du réseau, avant toute autre requête. Les cookies HttpOnly restent dans le navigateur jusque-là, mais le front ne s'en sert plus |
| R5 | handler + `Session.LogOut` | cookie absent, jeton inconnu ou session déjà terminée → 204 quand même |
| R6 | rien | la déconnexion ne touche que la `Session` ; une tâche IA en cours appartient au `UserId` et continue |

## Tables

`session_states` et `session_completed_steps` (une ligne chacune), `sessions.version` incrémentée. Aucune migration.

## Contrat

`DELETE /api/v1/auth/session` : `AllowAnonymous` (la déconnexion doit marcher avec un accès court échu, R4 ; la preuve est le cookie `cvia_rt`), en-tête `X-CvIa-Request: 1` requis.

- `Request` : aucun corps ; jeton lu dans `cvia_rt`. Un jeton déjà remplacé de la même session termine aussi la session (la déconnexion est l'action la plus prudente).
- `Response` : 204 dans tous les cas (audit M1 : un conflit de version avec un renouvellement concurrent est rejoué une fois par le dispatcher, `IRetriedOnConcurrencyConflict`, et les cookies sont effacés par un filtre quelle que soit l'issue), avec `Set-Cookie` qui efface `cvia_at` et `cvia_rt` (`Max-Age=0`, mêmes `Path`). `cvia_device` est gardé (c'est l'appareil, pas le compte).
- `Idempotency-Key` : non (R5 : la répétition ne produit aucune erreur).
- Erreurs : 403 `CSRF_HEADER_MISSING`, 429 (limiteur `session`). Aucune erreur métier.
- Le JWT d'accès déjà émis reste valable jusqu'à son échéance (15 min au plus) ; le cookie est effacé et la session n'est plus renouvelable (Q12).

## Crédits

Sans objet (R6).

## Tâche de fond, ports externes, lectures, événements

Sans objet. Aucun événement : une déconnexion n'intéresse aucun autre module.

## Pas d'écriture

1. `Session.LogOut` : tests unitaires R2, R5 (deux déconnexions : une seule étape), session expirée.
2. `LogOutHandler` avec fakes : cookie absent ou jeton inconnu → aucun refus.
3. Endpoint : E2E S2 (deux sessions, une seule terminée), S3 (déconnexion puis renouvellement refusé `SESSION_ENDED`), S4 (double appel → deux 204), cookies effacés.
4. Front : avertissement R1, effacement R3, file hors ligne R4 (tests Vitest).

## Questions techniques

Voir la conception commune §15 : Q12.
