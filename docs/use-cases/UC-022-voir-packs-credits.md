# UC-022 : Voir les packs de crédits de son pays

**Statut** : terminé le 2026-12-21 (métier et conception validés le 2026-12-21 ; mode light, sans agents)
**Module** : `Billing`
**Exigence PRD** : `PAY-01` (écran E17)
**En tant que** candidat connecté, **je veux** voir les packs de crédits de mon pays avec leur prix, **pour** savoir combien coûte une recharge avant de payer.
**Coût en crédits** : 0
**Périmètre critique** : oui (crédits et paiements : le prix affiché est celui qui sera payé). Lecture seule de données de référence.

---

# Partie 1 : métier

## Avant et après

- **Avant** : le candidat est connecté.
- **Après, si tout va bien** : l'onglet Crédits montre, sous le solde, les packs du pays du compte : nombre de crédits, prix en devise locale, un pack mis en avant. Rien n'est écrit.
- **Après, en cas de refus** : sans objet (lecture). Un pays sans pack affiche un état vide explicite.

## Règles

| # | Règle | Exemple | Source |
|---|---|---|---|
| R1 | Les packs affichés sont ceux du **pays du compte**, jamais d'un autre pays, quel que soit le réseau ou la langue de l'interface. | Compte camerounais, interface en anglais : packs en FCFA. | PRD §6 (paramétrage par pays) ; `PAY-01` |
| R2 | Chaque pack montre son nombre de crédits, son nom et son prix en devise locale. Le prix vient de la base, jamais du code. | « Standard · 30 crédits · 2 500 FCFA ». | `PAY-01` ; CLAUDE.md (prix relu en base) |
| R3 | Au plus **un** pack par pays est mis en avant : « Le plus choisi ». | Standard. | décision du user 2026-12-21 (Q3) |
| R4 | Les packs sont présentés dans l'ordre fixé par pays (du plus petit au plus grand au Cameroun). | Découverte, Standard, Pro. | `[HYPOTHÈSE]` |
| R5 | Tout compte connecté voit les packs, avec ou sans numéro vérifié. Le numéro vérifié ne sera exigé qu'au paiement (UC-023). | Compte Google sans numéro : il voit les packs. | décision du user 2026-12-21 (Q2) |
| R6 | Un pays sans pack affiche « La recharge n'est pas encore ouverte dans votre pays ». Le solde et l'historique restent visibles. | Futur 2e pays avant son paramétrage. | décision du user 2026-12-21 (Q4) |
| R7 | Tant que la recharge (UC-023) n'existe pas, le bouton « Recharger » reste désactivé avec « Bientôt disponible ». | | CLAUDE.md (un bouton désactivé dit pourquoi) |

Packs du Cameroun (seed, modifiable plus tard par l'admin) : décision du user 2026-12-21 (Q1).

| Code | Nom (FR / EN) | Crédits | Prix | Mis en avant |
|---|---|---|---|---|
| `discovery` | Découverte / Starter | 10 | 1 000 FCFA | non |
| `standard` | Standard / Standard | 30 | 2 500 FCFA | oui |
| `pro` | Pro / Pro | 70 | 5 000 FCFA | non |

## Déroulement

1. Le candidat ouvre l'onglet Crédits.
2. L'écran lit le solde et l'historique (UC-021), et les packs de son pays.
3. Il voit les packs, celui mis en avant, et le bouton « Recharger » désactivé (R7).

## Étapes de l'objet

Sans objet : un pack est une donnée de référence, sans cycle de vie dans ce cas d'usage.

## Pays et langue

- **Varie par pays** : la liste des packs, leurs crédits, leurs prix, la devise, le pack mis en avant, l'ordre.
- **Varie par langue** : le nom du pack (traduit à partir de son code) et l'écriture du prix (« 2 500 FCFA » en français, « FCFA 2,500 » en anglais).
- **Ne varie pas** : un crédit vaut un crédit partout ; le solde n'a pas de devise.

## Scénarios

**S1 (R1, R2, R4) : les packs du Cameroun**
- Étant donné un compte du Cameroun
- Quand il ouvre l'onglet Crédits
- Alors il voit Découverte 10 crédits à 1 000 FCFA, Standard 30 crédits à 2 500 FCFA, Pro 70 crédits à 5 000 FCFA, dans cet ordre

**S2 (R3) : le pack mis en avant**
- Étant donné les packs du Cameroun
- Alors seul Standard porte « Le plus choisi »

**S3 (R5) : un compte Google sans numéro**
- Étant donné un compte du Cameroun sans numéro
- Quand il ouvre l'onglet Crédits
- Alors il voit les mêmes packs

**S4 (R6) : un pays sans pack**
- Étant donné un compte d'un pays sans pack
- Quand il ouvre l'onglet Crédits
- Alors il lit « La recharge n'est pas encore ouverte dans votre pays », et voit son solde et son historique

**S5 (R2) : l'interface en anglais**
- Étant donné un compte du Cameroun avec l'interface en anglais
- Alors le prix s'écrit « FCFA 2,500 » et le nom « Standard »

## Hors périmètre

- Choisir un pack et payer (UC-023, Mobile Money, numéro vérifié exigé).
- Créer, modifier ou retirer un pack (Admin, phase 3).
- Changer de pays (UC-007b).

## Questions ouvertes

| Question | Recommandation | Réponse du user |
|---|---|---|
| Q1. Quels packs au Cameroun ? | 3 packs : 10 = 1 000, 30 = 2 500, 70 = 5 000 FCFA | Comme recommandé (2026-12-21) |
| Q2. Qui voit les packs ? | Tout compte connecté | Comme recommandé (2026-12-21) |
| Q3. Que montrer en plus des crédits et du prix ? | Un pack « le plus choisi », pas de prix par crédit | Comme recommandé (2026-12-21) |
| Q4. Pays sans pack ? | État vide explicite | Comme recommandé (2026-12-21) |

---

# Partie 2 : conception

**Statut** : validée par le user le 2026-12-21 (T1 à T4 comme recommandé). Écrite par la session principale (pas d'agent).

## Agrégat

Aucun : lecture seule de données de référence. Pas de code de domaine.

## Tables

| Table | Colonnes | Nombre (7 max) | Clés, index, contraintes |
|---|---|---|---|
| `credit_packs` (nouvelle) | `id uuid`, `country_code char(2)`, `code text`, `credits integer`, `price_minor bigint`, `position smallint`, `is_featured boolean` | 7 | PK `id` ; FK `billing_countries(country_code)` ; unique `(country_code, code)` ; unique `(country_code, position)` (sert aussi d'index de lecture) ; unique partiel `(country_code) WHERE is_featured` (R3) ; `CHECK (credits > 0)`, `CHECK (price_minor > 0)`, `CHECK (code ~ '^[a-z][a-z0-9_]{0,31}$')` |
| `billing_countries` (existante) | + `currency char(3)` | 3 | `CHECK (currency ~ '^[A-Z]{3}$')` ; seed `CM = XAF` |

- `price_minor` : le prix en plus petite unité de la devise (ISO 4217). Le franc CFA n'a pas de décimales : 2 500 FCFA = `2500`. Le front convertit avec `Intl` (nombre de décimales de la devise).
- La devise est un réglage du pays, pas du pack : tous les packs d'un pays ont la même devise.
- Pas de colonne « actif » : retirer un pack est le rôle de l'Admin (YAGNI). Une fois UC-023 livré, un pack payé ne se supprime plus (les paiements le référenceront).

Migration `CreditPacks` : une table nouvelle, une colonne ajoutée (`currency`, valeur `XAF` pour la ligne CM existante), le seed des 3 packs. Elle ne détruit rien.

## Contrat

**`GET /api/v1/me/credit-packs`** : les packs du pays du compte. `RequireAuthorization`.

- `Response` 200 (`CreditPacksReadModel`) :
  ```json
  { "currency": "XAF",
    "packs": [ { "id": "…", "code": "standard", "credits": 30, "priceMinor": 2500, "isFeatured": true } ] }
  ```
- Ordre : `position` croissante (R4).
- Pays sans pack ou sans réglage : `{ "currency": null, "packs": [] }`, jamais 404 (R6).
- Erreurs : 401.

## Crédits

Aucun mouvement.

## Tâche de fond

Sans objet.

## Ports externes

Aucun.

## Lectures

`GetMyCreditPacks` (`Application/Billing/Queries/GetMyCreditPacks`) :

1. Le pays du compte se lit par la query d'`Identity` `GetMeQuery` (`IQueryDispatcher`) : « pour lire ailleurs, par une query » (backend/CLAUDE.md). `Billing` ne lit pas la table `users`.
2. Port `ICreditPacksReader.ForCountry(countryCode)`, deux requêtes LINQ `AsNoTracking` sur une table chacune : `billing_countries` par clé (devise), puis `credit_packs` par `country_code` triée par `position` (index unique `(country_code, position)`).

Les packs ne sont pas des données d'un utilisateur : pas de filtre `user_id` (backend/CLAUDE.md, données de référence publiques). Le pays, lui, vient du compte du JWT (R1).

## Événements

Aucun.

## Front

- `modules/candidate/credits` : gateway `listMyCreditPacks`, lecture RTK Query `getMyCreditPacks` (nouveau tag `CreditPacks`), `CreditsFactory.packsFromApi`.
- Règle pure `models/CreditPack.ts` : `priceInMajorUnits(priceMinor, currency)` (décimales de la devise par `Intl`), et le nom à partir du code (code inconnu : pas de nom, seulement les crédits).
- Onglet Crédits (E17) : section « Recharger » entre le solde et l'historique, une carte par pack (nom, crédits, prix `formatNumber` en `style: currency`), badge « Le plus choisi » ; 4 états (chargement, relecture, erreur avec « Réessayer », vide R6).
- Le bouton « Recharger » de la barre d'action reste désactivé, « Bientôt disponible » (R7).
- Textes FR et EN : `pages.credits.packs.*`.

## Pas d'écriture (TDD)

1. Lecture `GetMyCreditPacks` avec fakes : pays du compte transmis au lecteur (R1), pays sans pack (R6) (unit).
2. Persistance : seed CM (3 packs, ordre, un seul mis en avant), unicité du pack mis en avant, `CHECK` sur crédits et prix (intégration). Migration relue.
3. E2E HTTP : compte CM → `GET /me/credit-packs` renvoie XAF et les 3 packs dans l'ordre (S1, S2) ; compte sans numéro, mêmes packs (S3) ; 401 sans session.
4. Front : conversion de l'API, prix en unités, nom par code, lecture par le gateway injecté (S1, S4, S5).

Seed de démo : les 3 packs du Cameroun par la migration.

## Questions techniques

| # | Question | Recommandation | Réponse du user |
|---|---|---|---|
| T1 | Le pays du compte est dans `Identity`. Comment `Billing` le connaît-il ? | Par la query `GetMeQuery` d'`Identity`, envoyée depuis le handler. La route `/me/credit-packs` garantit R1 côté serveur, comme le fera le paiement (UC-023). Autre choix écarté : le front passe le pays (`/countries/CM/credit-packs`), plus simple, mais le serveur ne garantirait plus R1. | Décision du user (2026-12-21) : comme recommandé |
| T2 | Où ranger la devise ? | Colonne `currency` dans `billing_countries` (réglages `Billing` par pays), pas dans `countries` d'`Identity`. | Décision du user (2026-12-21) : comme recommandé |
| T3 | Retirer un pack ? | Pas de colonne « actif » maintenant (YAGNI) ; l'Admin l'ajoutera. | Décision du user (2026-12-21) : comme recommandé |
| T4 | Audit `backend-security` (périmètre crédits et paiements) sans agent. | Je le fais moi-même à l'étape 6, comme pour UC-020. | Décision du user (2026-12-21) : comme recommandé |

---

# Partie 3 : réalisation

## Écart à la conception

- Le lecteur lit d'abord les packs, puis la devise : un pays sans pack renvoie `{ currency: null, packs: [] }` sans seconde requête (R6). La conception donnait l'ordre inverse ; le résultat est le même.
- Tests de persistance plus larges que prévu : position en double, code mal formé et devise en minuscules sont aussi refusés par la base.
- S3 (compte sans numéro) n'a pas de test E2E : le handler ne lit que le pays du compte et ignore le numéro, ce que le test unitaire R1 couvre.
- Front : la section des packs est dans le bloc du solde ; si la lecture du solde échoue, l'écran montre l'erreur du solde (avec « Réessayer ») et pas les packs.
- Migration : `currency` est ajoutée avec la valeur `''`, puis la ligne `CM` passe à `XAF` avant la pose du `CHECK`. Une autre ligne dans `billing_countries` ferait échouer la migration (échec sûr, rien d'écrit) ; aujourd'hui il n'y a que `CM`.

## Lecture (`EXPLAIN`, PostgreSQL 17)

| Requête | Plan | Tampons |
|---|---|---|
| packs du pays, triés par `position` | `Index Scan using ux_credit_packs_country_position`, sans tri | 2 |
| devise du pays | `Index Scan using pk_billing_countries` | 2 |

## Audit sécurité (session principale, T4)

Vérifié : route `RequireAuthorization` (401 testé) ; le pays vient du compte du jeton (`GetMeQuery`), jamais du client ; aucune donnée d'un utilisateur dans la réponse et aucun id en entrée (pas d'IDOR) ; prix lus en base, `CHECK price_minor > 0` ; requêtes LINQ paramétrées ; aucun secret. Compte supprimé avec un jeton encore valide : 404 (`GetMeQuery`).

**0 critique, 0 important.** Points notés :

| Réf. | Quand | Quoi |
|---|---|---|
| m1 | UC-023 | le paiement reçoit un id de pack : il doit relire le pack en base, vérifier que son pays est celui du compte, et ne jamais prendre un prix ou un nombre de crédits venus du client |
| m2 | UC-023 | le front garde les packs 1 h en cache : le prix payé est celui relu à la création du paiement, enregistré avec lui, et l'écran de paiement affiche ce prix-là |
| m3 | avant la bêta | pas de limiteur sur `GET /me/credit-packs`, comme les autres lectures `GET /me` (deux lectures indexées) |
| m4 | UC-023 | un compte sans numéro vérifié voit les packs (S3, voulu) : le paiement doit exiger le numéro vérifié |

## Clôture (2026-12-21)

| Vérification | Résultat |
|---|---|
| Unit `Billing` | 15 / 15 |
| Intégration (`CreditPacksTests`) | rouge, puis 10 / 10 |
| E2E (`MyCreditPacksTests`) | rouge, puis 2 / 2 |
| Suite complète `dotnet test --solution CvIa.slnx` | 662 / 662 |
| `dotnet build -c Release` | 0 avertissement, 0 erreur |
| `dotnet format --verify-no-changes` | vert |
| Front `npm run check` | lint vert, 83 / 83, build vert |

Migration `CreditPacks` relue (une table, une colonne, seed des 3 packs du Cameroun, rien de détruit). `CvIa.Api.http` : `GET /me/credit-packs`. Données de démo : les packs par la migration.
