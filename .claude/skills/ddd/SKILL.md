---
name: ddd
description: "Conventions DDD du backend C# : agrégats, value objects, ports, erreurs métier, événements, cycle de vie par intentions et étapes terminées, propriété des données par UserId. À charger avant d'écrire ou modifier du code de domaine (CvIa.Domain), ou pour découper un module. Impose un domaine pur, une transaction = un agrégat, des événements au passé enregistrés par l'agrégat."
---

# DDD : Domain-Driven Design (C# / .NET)

> Références : `backend/CLAUDE.md` §I, `docs/domains.md`, `docs/events.md`, `docs/glossaire.md`.

## 1. Langue et langage ubiquitaire

- Le **code est en anglais** (types, méthodes, propriétés, événements, dossiers) ; les commentaires, rares, sont en français.
- Le vocabulaire vient du PRD et se traduit **toujours de la même façon** : `docs/glossaire.md` tient le tableau des termes métier et de leur nom dans le code, et tout nouveau terme y entre avant d'être codé. Exemples : CV global `MasterCv`, CV adapté `TailoredCv`, offre `JobOffer`, crédit `Credit`, pack `CreditPack`, recharge `TopUp`, parrainage `Referral`.
- Signale les faux amis dans le glossaire : « version » (version d'un CV ou version de concurrence), « score » (qualité ou correspondance), « modèle » (modèle de mise en page ou modèle d'IA).

## 2. Modules

- `Identity`, `Cv`, `JobOffers`, `Ai`, `Billing`, `Documents`, `Referral` et `Admin` sont des **modules** d'une même application, pas des services. Un module regroupe un ensemble cohérent de concepts.
- Pour **écrire** dans un autre module, passe par un **événement**. **Lire** un autre module est permis, par une query. Un handler n'appelle jamais le handler ni le repository d'écriture d'un autre module.
- `Shared` n'accueille qu'un concept utilisé par **au moins trois modules** et stable (`Money`, `AggregateRoot`, erreurs de base).
- Un **système externe** (IA, Mobile Money, SMS, stockage, site d'offres) passe par une couche de traduction dans `Infrastructure`. Aucun type de SDK n'entre dans `Domain` ni dans `Application`.
- L'effort est proportionné : le cœur (CV adapté, crédits, offres) se modélise finement ; le générique (fichiers, profil) reste simple.

## 3. Le domaine ne dépend de rien

`CvIa.Domain` n'a **aucune** référence de projet ni de paquet. Il ne contient ni attribut EF ou JSON, ni `ILogger`, ni `HttpClient`, ni `DateTime.UtcNow`, ni `Guid.NewGuid()`. Les dépendances entrent par des **ports** (interfaces), déclarés dans `Domain/<Module>` pour les repositories et dans `Application/<Module>/Ports` pour les services externes. Un port de repository parle en objets de domaine, jamais en `Record` EF.

```csharp
// Domain/Cv/ITailoredCvRepository.cs
public interface ITailoredCvRepository
{
    Task<TailoredCv> GetOfOwner(Guid userId, Guid id, CancellationToken ct);   // TailoredCvNotFound
    Task<TailoredCv?> FindOfOwner(Guid userId, Guid id, CancellationToken ct);
    Task Save(TailoredCv cv, CancellationToken ct);
}
```

## 4. Agrégats

- Un agrégat se **conçoit par ses invariants réels** : il regroupe ce qui doit rester cohérent **à tout instant**. Il reste petit : la racine et le minimum d'entités et de VO.
- La **racine est le seul point d'entrée**, et un autre agrégat se référence **par son id** (`JobOfferId`, `MasterCvVersionId`), jamais par objet.
- **Constructeur privé et fabriques statiques** : `TailoredCv.GenerateFrom(...)` valide et enregistre l'événement de naissance ; `TailoredCv.Restore(snapshot)` reconstitue depuis la base **sans rejouer aucune règle**.
- La **mutation passe par une méthode métier** nommée par l'intention (`Rename`, `ApplyAiEdit`, `RestoreVersion`), jamais par un setter public. Les collections sont exposées en `IReadOnlyList<T>`.
- La **lecture passe par `ToSnapshot()`**, un `sealed record`, pour le mapper de persistance. **Aucune décision** ne se prend sur un snapshot dans un handler.
- **C'est l'agrégat qui enregistre ses événements** (`Record(new TailoredCvRenamed(...))`, hérité de `AggregateRoot`).
- **Concurrence** : chaque racine porte une `Version`. Une modification fondée sur un état périmé échoue (`ConcurrencyConflictError`).

```csharp
public sealed class CreditAccount : AggregateRoot
{
    private long _available;
    private CreditAccount(Guid userId, long available, int version) : base(isNew: false, version)
        => (UserId, _available) = (userId, available);

    public Guid UserId { get; }

    public static CreditAccount Restore(CreditAccountSnapshot s) => new(s.UserId, s.Available, s.Version);

    public CreditReservation Reserve(Guid reservationId, CreditCost cost, Guid aiJobId, DateTimeOffset at)
    {
        if (cost.Value > _available) throw new InsufficientCredits(_available, cost.Value);   // R9
        _available -= cost.Value;
        Record(new CreditsReserved(UserId, reservationId, aiJobId, cost.Value, at));
        return new CreditReservation(reservationId, cost.Value);
    }
}
```

### Cycle de vie

Un agrégat qui a plusieurs statuts (`AiJob`, `Payment`, réservation de crédits) n'a **pas** de champ `Status` modifiable. Il enregistre des **intentions** et des **étapes terminées**, et son statut se déduit de la dernière étape confirmée (skill `table-design`). Une transition interdite lève une erreur nommée.

## 5. Une transaction = un agrégat

Par défaut, une commande modifie **un** agrégat. Un agrégat et ses entités enfants comptent pour un, même s'ils sont rangés dans plusieurs tables.

Exception assumée : un **`IDomainEvent`** dont l'abonné modifie un autre agrégat **dans la même transaction**, seulement si une règle métier exige leur cohérence au même instant. Elle se documente dans `docs/events.md`. Exemple : générer un CV adapté et réserver ses crédits (R8) doivent réussir ou échouer ensemble.

Hors de ce cas, la cohérence est **éventuelle** : `IIntegrationEvent` par l'outbox, consommateur idempotent, compensation (remboursement) si l'effet échoue.

## 6. Value objects

- Un VO n'existe que s'il **porte une règle** : `PhoneNumber` (E.164), `Money` (unités mineures + ISO 4217), `CreditCost` (strictement positif), `MatchScore` (0 à 100), `CvLanguage` (`fr`, `en`).
- Il est un `readonly record struct` ou un `sealed record`, immuable, **auto-validé** par une erreur métier nommée, et porte son comportement (`money.Add`).
- Un VO qui contient un secret (OTP, jeton) a un `ToString()` muet (`"[redacted]"`).

## 7. Invariants, validation, services de domaine

- Un **invariant** (toujours vrai pour l'agrégat) lève une erreur métier dans l'agrégat ou le VO.
- Une **entrée invalide** (forme, longueur, format) est arrêtée par la validation de la `Request`, avec un 400 et non une erreur de domaine.
- **L'agrégat ne protège que ce qu'il voit.** Une règle qui demande d'autres instances (bonus d'inscription une seule fois par numéro, unicité d'un code de parrainage) relève d'un **service de domaine** ou du handler, **et** d'une contrainte `UNIQUE` en base qui tranche les courses.
- **Règle R5 (anti-invention)** : c'est un **service de domaine pur** (`FabricationGuard`). Tout employeur, diplôme, date ou compétence d'un CV adapté doit exister dans le CV global ou dans les réponses de l'utilisateur, et la vérification est testée unitairement.
- Le handler orchestre et ne porte **aucune règle**. Il n'y en a pas non plus dans un endpoint, un mapper, une configuration EF ou un abonné.

## 8. Repositories

Il y a un repository **par racine d'agrégat** qui en a besoin : le port dans `Domain/<Module>`, l'adapter `Ef<X>Repository` dans `Infrastructure`, le fake `InMemory<X>Repository` dans `tests/CvIa.UnitTests/Fakes`. `Get*` lève `NotFoundError`, `Find*` renvoie `null`. **Toute méthode prend le `userId`** du propriétaire, sauf pour une donnée de référence.

## 9. Erreurs métier

La hiérarchie vit dans `Domain/Shared/Errors`, sans dépendance HTTP : `DomainError` (abstraite, avec un `Code` stable) se décline en `NotFoundError`, `ConflictError` (dont `ConcurrencyConflictError`) et `BusinessRuleViolation`. Chaque règle a son erreur **nommée par l'intention** dans `Domain/<Module>/Errors` (`InsufficientCredits : BusinessRuleViolation`, code `INSUFFICIENT_CREDITS`), que le front traduit. Une panne système n'est **jamais** attrapée dans un handler.

## 10. Événements

- Un événement est **un fait du métier, au passé** : `MasterCvCreated`, `TailoredCvGenerated`, `CreditsReserved`, `CreditsDebited`, `CreditsRefunded`, `PaymentConfirmed`, `ReferralRewarded`. Jamais un nom de CRUD (`*Saved`, `*Updated`).
- C'est un `sealed record` immuable qui porte les **identifiants** utiles (dont `UserId`) et la date du fait (`OccurredAt`, reçue du handler). Il ne contient aucune donnée personnelle superflue, ni contenu de CV, ni numéro de téléphone.
- Un `IIntegrationEvent` a un `Type` (`billing.payment_confirmed`), qui est un contrat. Son consommateur est idempotent.
- Tout nouvel événement est documenté dans `docs/events.md`.

## 11. Propriété des données

- Chaque CV, offre soumise, lettre, fichier, paiement, tâche IA et mouvement de crédits appartient à **un `UserId`**. Une opération ne touche jamais les données de deux utilisateurs.
- Les cas transverses légitimes sont : l'**administration** (rôle admin), le **cache d'analyse d'offre** partagé par URL (R12, données publiques de l'offre seulement) et le **parrainage** (parrain et filleul, par événement).

## Anti-patterns à refuser

- Une règle métier dans un handler (`if` sur un snapshot), un endpoint, un mapper ou un abonné.
- Un handler qui publie l'événement à la place de l'agrégat.
- Un agrégat qui contient un autre agrégat ; un setter public ; une `List<T>` exposée mutable.
- Une référence EF Core ou ASP.NET Core dans `CvIa.Domain`.
- Un événement CRUD ; un VO sans règle ; `throw new Exception("...")` ou `InvalidOperationException` pour une règle métier.
- `DateTime.UtcNow` ou `Guid.NewGuid()` dans le domaine : la date vient de `TimeProvider` (par le handler) et l'id de la `Command` ou d'`IIdGenerator`.
- Un champ `Status` modifié en place.

## Checklist

- [ ] Terme pris dans le glossaire, code en anglais ?
- [ ] L'agrégat protège un invariant réel, et une règle qui demande d'autres instances est dans un service + une contrainte en base ?
- [ ] Une transaction = un agrégat, ou exception §5 documentée ?
- [ ] Aucune règle dans le handler, et l'agrégat enregistre ses événements ?
- [ ] `CvIa.Domain` sans dépendance (tests d'architecture verts) ?
- [ ] VO porteurs de règle, auto-validés ?
- [ ] Événement au passé, avec `UserId` et `OccurredAt`, documenté ?
- [ ] Plusieurs statuts : intentions et étapes terminées, sans `Status` modifiable ?
- [ ] `UserId` vérifié sur toute écriture ?
