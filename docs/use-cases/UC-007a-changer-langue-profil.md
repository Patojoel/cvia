# UC-007a : Changer la langue de l'interface depuis le profil

**Statut** : terminé (2026-12-21) ; parties métier et technique validées par le user ; les `[HYPOTHÈSE]` ci-dessous sont acceptées par le user, à reconfirmer quand le PRD sera déposé
**Module** : `Identity`
**Exigence PRD** : `AUTH-04` (écran E20 « Profil », PRD §11)
**En tant qu'** utilisateur connecté, **je veux** changer la langue de l'interface depuis mon profil, **pour** utiliser l'application et recevoir ses messages dans la langue que je lis le mieux.
**Coût en crédits** : 0 `[HYPOTHÈSE]` : un réglage du compte n'utilise ni l'IA ni un service payant ; le tableau du PRD §5 n'est pas dans le dépôt (voir les questions).
**Périmètre critique** : non (seul le compte de la session est modifié ; aucune donnée d'un autre utilisateur, aucun crédit).

> **Découpage proposé** : la fiche du backlog « UC-007 Changer sa langue ou son pays » réunit deux actions aux règles distinctes. Cette fiche traite la **langue** (UC-007a). Le **pays** (UC-007b) touche la devise, les packs, les moyens de paiement et les conventions de CV, dépend de `Billing`, et n'a aucun parcours possible tant que seul le Cameroun est ouvert. Voir la question Q1.

---

# Partie 1 : métier (`usecase-writer`)

## Avant et après

- **Avant** : l'utilisateur est connecté sur ce téléphone (UC-003, UC-004, UC-005) et ouvre son profil (E20).
- **Après, si tout va bien** : la nouvelle langue s'applique aussitôt à tout l'écran, reste gardée sur le téléphone et devient la langue du compte : elle vaut à chaque connexion, sur tout téléphone, et pour les messages envoyés ensuite au compte.
- **Après, en cas de refus** : la langue du compte et celle de l'écran restent inchangées. Rien d'autre n'est touché (solde, CV, session).

## Règles

| # | Règle (refus d'abord) | Exemple | Source |
|---|---|---|---|
| R1 | Seul un utilisateur connecté change la langue de son compte, et seulement de ce compte. Un visiteur garde le choix local de UC-001. | Session terminée sur le téléphone : refus, la langue du compte ne change pas, l'écran de connexion s'affiche. | PRD §11 E20 ; UC-005 |
| R2 | Seuls le français et l'anglais sont acceptés. | Demande forgée avec « portugais » : refusée, langue inchangée. | PRD §3, §6 (UC-001 R1) |
| R3 | Choisir la langue déjà active ne change rien et ne produit aucune erreur. | Compte en français, l'utilisateur touche « Français » : rien ne se passe. | `[HYPOTHÈSE]` (comme UC-006 R5) |
| R4 | Le changement s'applique à tout l'écran immédiatement, sans rechargement. | Profil en français, choix « English » : le profil et le menu passent en anglais. | PRD §7 ; UC-001 R3 |
| R5 | La langue choisie devient celle du compte : elle s'applique à chaque connexion, sur tout téléphone. | Passage en anglais sur le téléphone, puis connexion sur la tablette réglée en français : interface en anglais. | PRD §9 (`UiLanguage`) ; UC-003 R9, UC-004 R6 |
| R6 | Elle remplace aussi le choix gardé sur le téléphone : après une déconnexion, l'écran de connexion reste dans la nouvelle langue. | Passage en anglais, puis déconnexion : écran de connexion en anglais. | UC-001 R4, UC-006 R3 |
| R7 | Sans réseau, le choix s'applique sur le téléphone tout de suite et part vers le compte au retour du réseau, sans nouveau geste. | Passage en anglais dans un taxi sans réseau : écran en anglais ; le compte est en anglais dès le retour du réseau. | PRD §7 (réseau instable) ; envoi différé `[HYPOTHÈSE]` (comme UC-006 R4) |
| R8 | Deux changements venus de deux téléphones : le dernier reçu l'emporte. | Anglais sur le téléphone à 10 h 00, français sur la tablette à 10 h 01 : le compte est en français. | `[HYPOTHÈSE]` |
| R9 | Les messages que le service envoie ensuite au compte (SMS, e-mails) sont rédigés dans la langue du compte. | Compte passé en anglais, puis code de confirmation de suppression du compte (UC-010) : SMS en anglais. | PRD §6 (textes des SMS et e-mails en FR et EN) ; application au compte connecté `[HYPOTHÈSE]` |
| R10 | La langue de l'interface ne change ni la langue des CV existants, ni celle des CV à venir. | Interface passée en anglais, CV global en français : il reste en français, et un nouveau CV adapté peut être en français. | PRD §6 ; UC-001 R7 |
| R11 | Le changement ne touche ni le solde, ni les CV, ni la session, ni les générations en cours, et ne coûte rien. | Changement pendant la génération d'un CV adapté : la génération continue, aucun crédit en plus n'est débité. | PRD §5 `[HYPOTHÈSE]` (coût 0) |

## Ce que l'écran dit en cas de refus

| Cas | Pourquoi | Quoi faire ensuite |
|---|---|---|
| Session terminée ou expirée (R1) | il faut être connecté pour changer le réglage du compte | se reconnecter ; la langue de l'écran de connexion reste celle du téléphone |
| Langue non prise en charge (R2) | seuls le français et l'anglais existent | choisir l'une des deux (cas d'une demande forgée : l'écran ne propose rien d'autre) |
| Réseau coupé (R7) | ce n'est pas un refus | rien : le choix partira au retour du réseau |

## Déroulement

1. Sur son profil (E20), l'utilisateur voit la langue active et choisit l'autre (R2, R3).
2. L'écran passe aussitôt dans la nouvelle langue (R4), qui est gardée sur le téléphone (R6).
3. Le service enregistre la langue sur le compte (R1, R5), tout de suite ou au retour du réseau (R7, R8).

## Étapes de l'objet

Sans objet : la langue est une valeur du compte qui change ; aucune étape à suivre.

## Pays et langue

Varient : les textes de l'écran, et ceux des SMS et e-mails envoyés ensuite (R9), en français ou en anglais. Ne varient pas : la liste des langues (français et anglais dans tous les pays), le pays du compte (UC-007b), la langue des CV (R10). La langue proposée par défaut pour un pays (paramétrée en base) ne limite pas le choix : un compte camerounais peut être en anglais.

## Scénarios

**S1 (R1) : session terminée**
- Étant donné un téléphone dont la session est terminée et un compte en français
- Quand l'utilisateur demande le passage en anglais
- Alors la demande est refusée, le compte reste en français et l'écran de connexion s'affiche

**S2 (R2) : langue non prise en charge**
- Étant donné un compte en français
- Quand une demande de passage en portugais arrive
- Alors elle est refusée et le compte reste en français

**S3 (R3) : même langue**
- Étant donné un compte en français
- Quand l'utilisateur choisit le français
- Alors rien ne change et aucune erreur ne s'affiche

**S4 (R4, R5) : passage en anglais**
- Étant donné un compte en français, connecté sur ce téléphone
- Quand l'utilisateur choisit l'anglais
- Alors tout l'écran passe en anglais et le compte est en anglais

**S5 (R5) : la langue suit le compte sur un autre téléphone**
- Étant donné un compte passé en anglais sur le téléphone, et une tablette réglée en français
- Quand l'utilisateur se connecte sur la tablette
- Alors l'interface de la tablette est en anglais

**S6 (R6) : la langue survit à la déconnexion**
- Étant donné un compte passé en anglais sur ce téléphone
- Quand l'utilisateur se déconnecte
- Alors l'écran de connexion s'affiche en anglais

**S7 (R7) : sans réseau**
- Étant donné un compte en français et aucun réseau
- Quand l'utilisateur choisit l'anglais
- Alors l'écran passe en anglais tout de suite
- Et au retour du réseau, le compte est en anglais sans nouveau geste

**S8 (R8) : deux téléphones**
- Étant donné un passage en anglais reçu à 10 h 00 depuis le téléphone
- Quand un passage en français arrive à 10 h 01 depuis la tablette
- Alors le compte est en français

**S9 (R9) : message suivant dans la nouvelle langue**
- Étant donné un compte passé du français à l'anglais
- Quand le service lui envoie ensuite un SMS ou un e-mail
- Alors le texte est en anglais

**S10 (R10) : les CV ne changent pas de langue**
- Étant donné un CV global en français et une interface en français
- Quand l'utilisateur passe l'interface en anglais
- Alors le CV global reste en français

**S11 (R11) : génération en cours**
- Étant donné une génération de CV adapté en cours et un solde de 7 crédits après réservation
- Quand l'utilisateur passe l'interface en anglais
- Alors la génération se termine normalement et le solde n'est pas touché par le changement

## Hors périmètre

- Le changement de pays du compte : UC-007b (à écrire).
- Le choix de la langue par un visiteur non connecté : UC-001 (écran de bienvenue).
- La langue d'un CV et sa valeur proposée à la création : module `Cv`.
- D'autres langues (portugais, arabe) et l'écriture de droite à gauche : plus tard (PRD §6).
- Ce que peut faire un compte en cours de suppression : UC-010.

## Questions ouvertes

| Question | Recommandation | Réponse du user |
|---|---|---|
| Q1. Scinder UC-007 en UC-007a (langue) et UC-007b (pays) ? | Oui. La langue ne change que l'affichage et les messages ; le pays change devise, packs, moyens de paiement et conventions de CV, dépend de `Billing`, et n'a aucun parcours tant que seul le Cameroun est ouvert. Faire UC-007a maintenant ; écrire UC-007b avec ou après `Billing`, avant l'ouverture d'un 2e pays. En attendant, le pays s'affiche en lecture seule sur le profil. | Oui (2026-12-21) |
| Q2. Les SMS et e-mails envoyés à un compte connecté suivent-ils la langue du compte (R9) ? | Oui : la langue du compte, pas celle du téléphone qui fait la demande. | Oui, langue du compte (2026-12-21) |
| Q3. Sans réseau, le choix part-il au retour du réseau, et le dernier changement reçu l'emporte-t-il (R7, R8) ? | Oui aux deux : c'est le principe déjà retenu pour la déconnexion (UC-006 R4), et le cas est rare. | Oui aux deux (2026-12-21) |
| Q4. Un nouveau CV propose-t-il par défaut la langue de l'interface ? | Oui, comme simple proposition modifiable, à trancher dans la fiche du CV global (module `Cv`) ; R10 ne change pas. | Reporté au module `Cv` |
| Q5. Pendant les 30 jours qui précèdent la purge (`AUTH-05`), un compte en cours de suppression peut-il encore se connecter et changer sa langue ? | À trancher dans UC-010. S'il peut se connecter, le changement de langue reste permis : il est sans risque. | Reporté à UC-010 |
| Q6. Le changement de langue coûte-t-il 0 crédit (PRD §5) ? | Oui ; à confirmer quand le PRD sera déposé dans `docs/cahier-des-charges/`. | Oui, 0 crédit (2026-12-21) ; PRD à déposer plus tard |

## Questions déjà repérées pour UC-007b (pays)

À poser quand UC-007b sera écrit ; aucune n'est tranchée par ce que le dépôt cite du PRD.

1. Changer de pays est-il permis au MVP ? Recommandation : non tant qu'un seul pays est ouvert ; seul un pays actif pourra être choisi (comme UC-002 R1).
2. Le numéro vérifié garde-t-il l'indicatif d'un autre pays ? Recommandation : oui, le numéro reste l'identifiant du compte et ne change pas ; le changement de numéro est absent du PRD (UC-002).
3. Que devient le solde ? Recommandation : les crédits restent tels quels (ce sont des unités, pas de l'argent) ; seuls les packs, les prix et la devise des achats suivants changent.
4. Faut-il limiter les changements pour empêcher d'acheter des packs dans le pays le moins cher (paiement Mobile Money lié au pays) ? Recommandation : à voir avec `Billing` (délai entre deux changements, ou moyen de paiement du pays exigé).
5. Les CV déjà créés changent-ils de conventions ? Recommandation : non ; seules les générations suivantes suivent les conventions du nouveau pays.
6. Un paiement en cours pendant le changement ? Recommandation : il se termine dans la devise et le pays d'origine.

---

# Partie 2 : conception (`backend-architecture`)

**Statut** : validée par le user le 2026-12-21 (toutes les questions techniques tranchées).
**Taille** : une action (changer la langue du compte connecté), une commande, aucune table, aucune migration.
**Réutilise** : la conception commune `UC-001-006-identity-conception-commune.md` (agrégat `User`, VO `UiLanguage`, table `users`, cookies, CSRF, `GET /me`, `IRetriedOnConcurrencyConflict`).

## Agrégat

`User` (existant). La langue est **déjà portée par le compte** : propriété `User.Language` (`UiLanguage` : `Fr`, `En`), colonne `users.ui_language` (`text`, `CHECK (ui_language IN ('fr','en'))`).

- **Nouvelle méthode** `bool ChangeUiLanguage(UiLanguage language)` : si `language == Language`, renvoie `false` et ne change rien (R3) ; sinon remplace la langue et renvoie `true` (R5). `Language` passe de `{ get; }` à `{ get; private set; }`.
- Aucun événement enregistré (voir « Événements »), aucune date (rien ne la lit), aucun autre champ touché (R10, R11).
- Pas de nouvel invariant : `UiLanguage` est une énumération à deux valeurs, la langue reçue est donc toujours valide une fois la `Request` validée (R2).

### Où vit chaque règle

| Règle | Où | Refus |
|---|---|---|
| R1 | route authentifiée (`RequireAuthorization`) ; `UserId` lu dans `ICurrentUser` (claim `sub`), jamais dans le corps ni l'URL (`/me`) ; corps à membre inconnu refusé (`UnmappedMemberHandling = Disallow`) | 401 (jeton absent ou échu) ; 404 `USER_NOT_FOUND` si le compte du jeton n'existe plus |
| R2 | validation de la `Request` : `[Required]`, `[RegularExpression("^(fr|en)$")]` (comme `RequestOtpCodeRequest`) | 400 `errors.uiLanguage` |
| R3 | `User.ChangeUiLanguage` renvoie `false` ; le repository n'écrit rien (ni `ui_language` ni `version`) | aucun : 204 |
| R4, R6, R7 | front (voir « Contrat pour le front ») | |
| R5 | `User.ChangeUiLanguage` + `users.ui_language`, relu par `POST /auth/otp/verify` (`uiLanguage` de la réponse, UC-003 R9) et par `GET /me` (UC-004 R6) | |
| R8 | commande marquée `IRetriedOnConcurrencyConflict` (voir ci-dessous) | 409 `CONCURRENCY_CONFLICT` seulement après deux conflits de suite |
| R9 | rien à changer dans ce cas d'usage (voir « R9 : langue des messages ») | |
| R10 | structurel : la commande ne touche que `users` ; le module `Cv` n'existe pas encore et ne lira jamais `UiLanguage` pour un CV (UC-001 R7) | |
| R11 | structurel : une ligne `users` mise à jour, aucune session, aucun crédit, aucune tâche ; coût 0 | |

### R8 « le dernier reçu l'emporte » et la concurrence optimiste

La commande **garde le contrôle de version** et **rejoue une fois sur conflit**, comme `LogOut` : `ChangeUiLanguageCommand` implémente `IRetriedOnConcurrencyConflict`. Le dispatcher vide le suivi EF, relit le compte (nouvelle `version`) et réapplique la langue demandée.

- Effet : de deux demandes simultanées, celle qui valide en dernier écrit sa langue en dernier. C'est « le dernier reçu l'emporte », sans horodatage venu du client (donc aucune colonne de date).
- Pourquoi ne pas ignorer la version (`ExecuteUpdate` sans `version`) : `users.version` protège aussi les écritures à venir sur le compte (pays UC-007b, suppression UC-010, e-mail UC-008). Une écriture qui contourne la version passerait sous une suppression en cours sans la voir. Le rejeu respecte la règle du projet et donne le même résultat.
- « Reçu » s'entend à l'arrivée au serveur : un choix fait hors ligne à 10 h 00 et envoyé à 10 h 30 l'emporte sur un choix fait en ligne à 10 h 01 (accepté par le user, Q3 de la partie 1).

### R9 : langue des messages envoyés au compte

Constat sur le code actuel : le seul message envoyé est le **code OTP de connexion** (`RequestOtpCodeHandler` → `IOtpSender`, `OtpMessage.Language`), demandé par un **visiteur** non connecté ; sa langue est celle de la demande (`uiLanguage` du téléphone). **Aucun SMS ni e-mail n'est encore envoyé à un compte connecté** (pas d'expéditeur d'e-mail, pas de UC-008, UC-009 ni UC-010).

**Aucun changement de code requis dans UC-007a.** Règle à reporter dans les fiches UC-008, UC-009 et UC-010 (et tout envoi futur à un compte) : le handler qui envoie charge le `User` et passe `user.Language` au port d'envoi (`OtpMessage.Language`, futur message d'e-mail) ; la langue n'est **jamais** prise dans la requête, ni copiée dans un autre module : elle se lit au moment de l'envoi. S9 se teste donc dans UC-010 (code de suppression) et UC-008 (e-mail de confirmation).

## Tables

**Aucune nouvelle table, aucune colonne, aucune migration.**

| Table | Colonnes (type) | Nombre (7 max) | Clés, unicités, index |
|---|---|---|---|
| `users` (existante, inchangée) | `id uuid`, `country_code char(2)`, `ui_language text`, `phone_number text` (nullable), `version integer` | 5 | PK `id` ; `CHECK (ui_language IN ('fr','en'))` ; UNIQUE partiel `phone_number` ; FK `country_code` |

Écriture : `UPDATE users SET ui_language = @lang, version = @v + 1 WHERE id = @id AND version = @v` (générée par EF depuis le record suivi), seulement si la langue change.

## Contrat

`PUT /api/v1/me/ui-language` : authentifié (politique de repli + `RequireAuthorization()`), tag `Me`, nom `ChangeUiLanguage`, résumé « Changer la langue de l'interface du compte connecté ».

- En-têtes : `X-CvIa-Request: 1` obligatoire (CSRF, sinon 403 `CSRF_HEADER_MISSING`) ; cookie `cvia_at` (ou `Authorization: Bearer` pour le `.http` et les tests).
- `Request` : `ChangeUiLanguageRequest { required string UiLanguage }`, `[Required]`, `[RegularExpression("^(fr|en)$")]`. Exemple : `{ "uiLanguage": "en" }`. Aucun id (le compte est celui du jeton).
- `Response` du handler : `ChangeUiLanguageResponse(Guid UserId, string UiLanguage, bool IsChanged)`. **HTTP : 204 No Content**, sans corps, dans les deux cas (changé ou déjà active, R3). Le front a déjà appliqué la langue ; il relit `GET /me` s'il en a besoin.
- `PUT` est idempotent : rejouer la même demande (réseau instable, R7) donne le même état et le même 204.
- `Idempotency-Key` : non (ni crédit ni paiement).
- Limiteur de débit : aucun (voir Q5).
- Endpoint : `await commands.Send(ChangeUiLanguageMapper.ToCommand(body, user), ct); return TypedResults.NoContent();` (même forme que `LogOut`). `.Produces(204)`, `.ProducesValidationProblem()`, `.ProducesProblem(401, 403, 404, 409)`.

| Code | Cas | Corps |
|---|---|---|
| 204 | langue enregistrée, ou déjà active (R3) | aucun |
| 400 | langue autre que `fr`/`en`, champ manquant, membre inconnu (ex. `userId`) (R2) | ValidationProblem, `errors.uiLanguage` |
| 401 | jeton absent, invalide ou échu (R1) | ProblemDetails (authentification JWT) ; le front renouvelle puis rejoue |
| 403 | en-tête `X-CvIa-Request` absent | `code: CSRF_HEADER_MISSING` |
| 404 | compte du jeton introuvable | `code: USER_NOT_FOUND` (erreur existante) |
| 409 | deux conflits de version de suite (très rare) | `code: CONCURRENCY_CONFLICT` ; le front garde le choix en attente et réessaie |

Pas de code 422 : R2 est une entrée invalide (400), comme pour `uiLanguage` dans `POST /auth/otp/request` (UC-001, UC-002) ; l'écran ne propose jamais une autre langue.

**Pièces** (noms figés) :

| Pièce | Fichier |
|---|---|
| `User.ChangeUiLanguage` | `Domain/Identity/User.cs` |
| `IUserRepository.Get(Guid userId, ct)` → `User` ou `UserNotFound` | `Domain/Identity/IUserRepository.cs` (prend le `userId` : règle normale, pas d'exception) |
| `ChangeUiLanguageCommand(Guid UserId, UiLanguage Language) : ICommand<ChangeUiLanguageResponse>, IRetriedOnConcurrencyConflict` | `Application/Identity/Commands/ChangeUiLanguage/` |
| `ChangeUiLanguageResponse`, `ChangeUiLanguageHandler(IUserRepository users)` : `Get` → `ChangeUiLanguage` → `Save` → `Response` | idem |
| `ChangeUiLanguageRequest`, `ChangeUiLanguageMapper.ToCommand(body, ICurrentUser)` (`IdentityCodes.ParseLanguage`) | `Api/Identity/Requests/`, `Api/Identity/Mappers/` |
| `EfUserRepository.Get` (record **suivi**, table `users` seule, `User.Restore`) et `Save` d'un compte existant : met à jour `ui_language` et la `version` (valeur d'origine = version lue, puis +1) **seulement si la langue diffère** ; ne touche aucune autre table. Le commentaire « un compte n'est jamais réécrit » est à corriger | `Infrastructure/Identity/Persistence/EfUserRepository.cs` |
| `InMemoryUserRepository` : `Get` + mise à jour | `tests/CvIa.UnitTests/Fakes/` |
| enregistrement du handler | `Infrastructure/Identity/IdentityServiceCollectionExtensions.cs` |
| un appel `PUT` | `Api/CvIa.Api.http` |

## Crédits

Sans objet : 0 crédit (R11, Q6 de la partie 1), aucune écriture au grand livre.

## Lectures

Aucune nouvelle query.

| Query | Tables lues | Moyen |
|---|---|---|
| `GetMe` (existante, `GET /me`) : renvoie déjà `uiLanguage` | `users`, `user_emails`, `user_google_identities` | SQL pur (existant) |

Lecture côté écriture : `EfUserRepository.Get` lit `users` par sa clé primaire (une ligne). Pas d'étape `query-perf` à prévoir.

## Événements

Aucun. Aucun module ne réagit aujourd'hui à un changement de langue, et les envois futurs liront la langue du compte au moment d'envoyer (R9). Un événement `identity.ui_language_changed` ne s'ajoutera que le jour où un abonné réel en aura besoin. Rien à ajouter dans `docs/events.md`.

Note : `UserRegistered` porte la langue à la création. Aucun consommateur ne doit en garder une copie comme langue courante (elle deviendrait fausse après UC-007a) ; à rappeler quand `Referral` ou `Billing` s'y abonneront.

## Contrat pour le front

- **Écrire** : `PUT /api/v1/me/ui-language`, corps `{ "uiLanguage": "fr" | "en" }`, en-tête `X-CvIa-Request: 1` (ajouté par `HttpProvider`). Thunk `changeUiLanguageAsync` (écrit dans le module `auth`, qui porte déjà `/me`, son gateway et le stockage local ; le profil l'appelle) ; succès 204 → `invalidateTags([{ type: "Session", id: "ME" }])`.
- **R4, R6** : au choix sur E20, `setLanguage(...)` tout de suite (déjà fait : `ProfilePageView`), donc écran et stockage local changent avant toute réponse.
- **R7 (envoi différé)** : le choix est gardé en local comme **changement en attente** (une seule valeur, la dernière), puis envoyé tout de suite s'il y a du réseau, sinon au retour du réseau et au lancement de l'application. Il part **avant** `GET /me` dans `readSession` (même principe que `sendPendingLogOut`), pour qu'un `GET /me` encore ancien ne remette pas l'ancienne langue.
  - 204 ou 400 : on efface l'attente (400 = valeur impossible, inutile d'insister).
  - réseau absent, 409, 429, 5xx : on la garde et on réessaie plus tard, sans message (ce n'est pas un refus).
  - 401 : le renouvellement habituel, puis on rejoue ; si le renouvellement échoue (session terminée) : voir Q1.
- **R5 (connexion)** : après la vérification du code, `uiLanguage` de la réponse est déjà appliqué (`useAuthFlow.verify`). **À ajouter** : au retour de Google (`/app`), appliquer `me.uiLanguage` du `GET /me` (UC-004 R6, aujourd'hui non fait). Au lancement d'un téléphone déjà connecté : voir Q2.
- **Pays** : lecture seule sur E20 (`me.countryCode`, nom par `Intl.DisplayNames`), aucune route.
- **Types** : `npm run api:types` une fois l'endpoint écrit ; le contrat ci-dessus est figé, le front peut partir avec un faux gateway.
- **Tests Vitest** : S4, S6, S7 (attente gardée hors ligne, envoyée au retour, la dernière seulement), S8 côté envoi, et l'application de la langue du compte à la connexion (S5).

## Tests (backend)

| Niveau | Scénarios |
|---|---|
| Unit (`CvIa.UnitTests/Identity/`) | `Changes_the_account_language` (R5) ; `Choosing_the_active_language_changes_nothing` (R3 : `false`, langue inchangée) ; handler : `IsChanged`, compte absent → `UserNotFound` |
| Intégration (`Persistence/`) | mise à jour de `ui_language` et `version + 1` ; même langue → aucune écriture, `version` inchangée ; version périmée → `ConcurrencyConflictError` ; aucune autre table touchée |
| E2E (`Http/`) | S4 : `PUT en` → 204, puis `GET /me` = `en` ; S3 : même langue → 204 ; S2 : `pt` → 400, compte inchangé ; S1 : sans cookie → 401 ; sans `X-CvIa-Request` → 403 ; corps avec `userId` → 400 ; S5 : nouvelle connexion par code → `uiLanguage = en` ; S8 : deux `PUT` à la suite → le dernier gagne ; deux `PUT` simultanés → deux 204, aucun 409 ; R11 : session toujours renouvelable après le changement |
| Hors de ce cas | S6, S7 : front ; S9 : UC-010 et UC-008 ; S10 : module `Cv` ; S11 : modules `Ai` et `Billing` (garanti ici par construction : seule `users` est écrite) |

## Périmètre critique

**Non.** La route est authentifiée par le mécanisme existant (aucun `AllowAnonymous`, aucune politique nouvelle, aucun jeton émis ni révoqué) ; elle ne modifie que le compte du jeton, sans aucun id reçu du client (route `/me`, membres inconnus refusés), donc sans surface IDOR ; elle ne touche ni crédits, ni paiements, ni fichiers, ni données personnelles sensibles (une préférence de langue), ni secrets. En mode light, **`backend-security` n'est pas requis**. Le test E2E « corps avec `userId` → 400 » couvre le seul risque de propriété.

## Pas d'écriture

1. **Domaine** : tests rouges de `User.ChangeUiLanguage` (R3, R5), puis la méthode.
2. **Repository** : `IUserRepository.Get` + `Save` d'un compte existant (`EfUserRepository`, `InMemoryUserRepository`) ; tests d'intégration (mise à jour, aucune écriture si même langue, conflit de version).
3. **Commande** : `ChangeUiLanguage` (command, response, handler, `IRetriedOnConcurrencyConflict`), enregistrement DI ; tests unitaires du handler.
4. **HTTP** : `ChangeUiLanguageRequest`, mapper, `PUT /me/ui-language`, OpenAPI, appel `.http` ; tests E2E ci-dessus.
5. **Clôture** : `docs/domains.md` (commande `ChangeUiLanguage`), backlog ; aucune migration (`docs/migrations-history.md` : « UC-007a : aucune migration »), aucun événement. Puis `npm run api:types` et le front.

## Questions techniques

| # | Question | Recommandation | Réponse du user |
|---|---|---|---|
| Q1 | La partie 1 dit qu'en cas de refus « la langue de l'écran reste inchangée », mais R4 et R7 appliquent le choix **avant** la réponse. Si la session s'avère terminée (401, puis renouvellement refusé), que fait l'écran ? | Garder la nouvelle langue sur le téléphone (elle devient le choix local du visiteur, UC-001 R1, R6) et **abandonner** l'envoi : le compte reste dans son ancienne langue, qui reviendra à la prochaine connexion (UC-003 R9). Revenir en arrière serait déroutant après un écran déjà traduit. | Oui (2026-12-21) |
| Q2 | Un téléphone **déjà connecté** prend-il la langue du compte à son lancement suivant (ex. la tablette, après un changement fait sur le téléphone) ? R5 ne parle que de la connexion. | Oui : à chaque `GET /me` du lancement, s'il n'y a pas de changement en attente sur ce téléphone, appliquer `me.uiLanguage`. Les appareils restent alignés sur le compte (R8). | Oui (2026-12-21) |
| Q3 | Changement de langue fait hors ligne **puis** déconnexion hors ligne : UC-006 envoie la déconnexion « avant toute autre requête », la langue ne peut alors plus partir (401). | Accepter : la langue reste sur le téléphone (R6) mais n'atteint pas le compte. On ne retarde pas la déconnexion, qui protège un téléphone prêté ou perdu. | Oui (2026-12-21) |
| Q4 | Le code OTP de **connexion** d'un compte existant (UC-002, demandé par un visiteur) reste-t-il dans la langue du téléphone, et non dans celle du compte ? | Oui : la personne n'est pas encore connectée et lit l'écran dans la langue du téléphone ; R9 vise les messages envoyés à un compte **connecté** (UC-008, UC-010). Aucun changement à UC-002. | Oui (2026-12-21) |
| Q5 | Faut-il un limiteur de débit sur `PUT /me/ui-language` ? | Non pour l'instant : route authentifiée, sans coût (aucun SMS), répétition sans effet (R3), une ligne mise à jour. Un limiteur par utilisateur pour les routes authentifiées se décidera avec la première route coûteuse (IA). | Oui (2026-12-21) |
| Q6 | Confirmes-tu que ce cas ne touche pas le périmètre critique, donc pas de passage de `backend-security` en mode light ? | Oui (voir « Périmètre critique »). | Oui (2026-12-21) |
