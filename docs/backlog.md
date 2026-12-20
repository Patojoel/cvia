# Backlog

Un seul cas d'usage « En cours » à la fois (skill `backend-workflow`). L'ordre suit le planning du PRD (§12) : socle, puis cœur IA, puis bêta Cameroun.

## En cours

Aucun. Prochain : découper le module **Identity** avec `usecase-writer`.

## À faire

Les modules ci-dessous restent **à découper par `usecase-writer`**. Les identifiants viennent du PRD §4.

| Phase PRD | Module | Exigences |
|---|---|---|
| 1. Socle | Identity | AUTH-01 à AUTH-05 |
| 1. Socle | Billing (crédits, packs, recharge Mobile Money Cameroun) | AUTH-03, PAY-01 à PAY-03 |
| 1. Socle | Cv (CV global) | CVG-01 à CVG-06 |
| 2. Cœur IA | JobOffers | OFF-01 à OFF-05 |
| 2. Cœur IA | Cv (CV adaptés, lettres) | CVA-01 à CVA-05 |
| 2. Cœur IA | Cv (modification, versions) | EDIT-01 à EDIT-05 |
| 2. Cœur IA | Documents (modèles, PDF) | EXP-01 à EXP-03 |
| 3. Bêta | Referral | PAY-04 |
| 3. Bêta | Admin | pays, packs, moyens de paiement, prompts, coûts |

## Reporté (constats de l'audit sécurité UC-000)

À traiter au moment indiqué, pas avant.

| Quand | Quoi | Pourquoi |
|---|---|---|
| Avant le premier déploiement | `UseForwardedHeaders` (proxies connus de l'hébergeur), HSTS hors Development, `AllowedHosts` en Production, URL publiques depuis une option `PublicBaseUrl` (jamais `Request.Host`) | sans eux, le limiteur par IP voit l'IP du proxy, et un en-tête `Host` forgé empoisonne les liens envoyés |
| Avant le premier déploiement | Redis avec `requirepass` ou ACL, et TLS | Redis local sans mot de passe n'écoute que sur 127.0.0.1 |
| Cas d'usage Identity | Limiteur de débit (OTP par numéro et par IP, routes publiques), refresh token, révocation, durée de vie du jeton, claim de rôle admin | dépend de la conception d'Identity |
| Cas d'usage Identity | CORS avec `AllowCredentials` et `SameSite` si le refresh token passe en cookie | aujourd'hui, pas de cookie |
| Avant le premier déploiement | `/health` : séparer liveness (publique, sans base) et readiness (interne) | une requête en base par appel anonyme |
| Premier cas d'usage avec une contrainte d'unicité | traduction `23505` → `ConflictError` dans la persistance | prévu par `backend/CLAUDE.md` §I.5 |

## Terminés

- UC-000 : socle backend (2026-12-20). 78 tests verts, audit `backend-security` sans faille critique ; constats reportés ci-dessus.
