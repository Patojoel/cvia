# UC-xxx : <nom>

**Statut** : brouillon | métier validé le AAAA-MM-JJ | conception validée le AAAA-MM-JJ | terminé
**Module** : `<Module>`
**Exigence PRD** : `<AUTH-01 | CVA-01 | …>`
**En tant que** <rôle>, **je veux** <action>, **pour** <but>.
**Coût en crédits** : 0 | <n> (PRD §5)
**Périmètre critique** : non | oui (<lequel>)

---

# Partie 1 : métier (`usecase-writer`)

## Avant et après

- **Avant** : <ce qui doit être vrai pour commencer>
- **Après, si tout va bien** : <résultat garanti>
- **Après, en cas de refus** : <ce qui reste inchangé, crédits compris>

## Règles

| # | Règle (refus d'abord) | Exemple | Source |
|---|---|---|---|
| R1 | | | PRD §… / `<ID>` ou `[HYPOTHÈSE]` |

## Déroulement

1.

## Étapes de l'objet

| Étape | Demandée par | Confirmée par | Possible depuis | Informations à garder |
|---|---|---|---|---|

## Pays et langue

<ce qui varie selon le pays ou la langue, et ce qui ne varie pas ; sinon « sans objet »>

## Scénarios

**S1 (R1) : <le comportement en une phrase>**
- Étant donné
- Quand
- Alors

## Hors périmètre

-

## Questions ouvertes

| Question | Recommandation | Réponse du user |
|---|---|---|

---

# Partie 2 : conception (`backend-architecture`)

## Agrégat

<ce qui doit rester cohérent à tout instant ; transitions permises>

## Tables

| Table | Colonnes (type) | Nombre (7 max) | Clés, unicités, index |
|---|---|---|---|

## Contrat

`<MÉTHODE> /api/v1/<route>` : authentifié | admin | `AllowAnonymous` (raison)

- `Request` : <champs et validation> ; id généré par le front | par le backend
- `Response` : <champs> ; code de succès : 200 | 201 + Location | 202 + id de tâche | 204
- `Idempotency-Key` : requis | non
- Erreurs : 400, 401, 404, 409, 422, 429

| Règle | Code d'erreur (422) |
|---|---|
| R1 | |

## Crédits

| Moment | Écriture au grand livre | Montant |
|---|---|---|

## Tâche de fond

<ce qui sort de la requête ; étapes de l'AiJob ; nouvelle tentative ; notification SignalR ; sinon « sans objet »>

## Ports externes

| Port | Adapter prévu | En cas de panne |
|---|---|---|

## Lectures

| Query | Tables lues | Moyen |
|---|---|---|
| | 1 | LINQ EF Core |
| | 2 ou plus | SQL pur (`SqlQuery`) |

## Événements

| Fait (au passé) | `IDomainEvent` ou `IIntegrationEvent` | Qui réagit |
|---|---|---|

## Pas d'écriture

1.

## Questions techniques

| Question | Recommandation | Réponse du user |
|---|---|---|
