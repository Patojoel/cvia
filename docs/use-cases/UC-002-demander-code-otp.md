# UC-002 : Demander un code OTP

**Statut** : partie métier validée (2026-12-20)
**Module** : `Identity`
**Exigence PRD** : `AUTH-01`, `AUTH-04` pour le pays (écran E02 « Connexion », PRD §11)
**En tant que** visiteur, **je veux** recevoir un code OTP sur mon numéro de téléphone, **pour** prouver que ce numéro est à moi et me connecter.
**Coût en crédits** : 0
**Périmètre critique** : oui (authentification, limitation de débit, données personnelles)

---

# Partie 1 : métier (`usecase-writer`)

## Avant et après

- **Avant** : le visiteur n'est pas connecté. Il a choisi sa langue (UC-001).
- **Après, si tout va bien** : un code OTP de 6 chiffres part vers le numéro, par SMS ou WhatsApp. Il est valable 5 minutes. Le visiteur arrive sur la saisie du code (UC-003), avec un compte à rebours de 60 s avant de pouvoir demander un autre code.
- **Après, en cas de refus** : aucun code n'est envoyé, aucun compte n'est créé, le numéro saisi reste affiché pour être corrigé.

## Règles

| # | Règle (refus d'abord) | Exemple | Source |
|---|---|---|---|
| R1 | Le pays se choisit parmi les pays actifs, chacun avec son indicatif. La liste est paramétrée en base. Ce pays sera celui du compte. | Au lancement, seul le Cameroun est proposé. Un pays désactivé n'apparaît pas. | `AUTH-01`, PRD §6, §9 (`Countries.IsActive`) ; pays du compte : décision 2026-12-20 |
| R2 | Le numéro doit être valide pour le pays choisi. Il est enregistré au format international E.164. | Numéro trop court pour le Cameroun : refusé, aucun SMS. | `AUTH-01`, PRD §6 |
| R3 | Aucun code n'est envoyé tant que le visiteur n'a pas accepté les conditions d'utilisation et la politique de données. | Conditions non acceptées : la demande est refusée. | PRD §7 (consentement explicite) ; décision 2026-12-20 |
| R4 | Un numéro bloqué (3 codes faux, voir UC-003) ne reçoit aucun nouveau code avant la fin des 15 minutes d'attente. | Blocage à 10 h 00 : demande à 10 h 14 min 59 s refusée, demande à 10 h 15 min 00 s acceptée. | `AUTH-01` |
| R5 | Un nouveau code ne peut être demandé que 60 s après le précédent. | Code envoyé à 10 h 00 min 00 s : renvoi refusé à 59 s, accepté à 60 s. | PRD §11 E03 |
| R6 | Un numéro reçoit au plus 5 codes sur les 60 dernières minutes. | 5 codes entre 10 h 00 et 10 h 40 : 6e demande à 10 h 50 refusée, acceptée à 11 h 00 min 00 s. | décision du user 2026-12-20 ; fenêtre glissante `[HYPOTHÈSE]` |
| R7 | Un même appareil demande au plus 10 codes sur les 60 dernières minutes, tous numéros confondus. | 10 codes pour 10 numéros différents : 11e demande refusée. | décision du user 2026-12-20 ; fenêtre glissante `[HYPOTHÈSE]` |
| R8 | Le code a 6 chiffres et reste valable 5 minutes. Un nouveau code annule le précédent. | Code A envoyé, puis code B : seul B est accepté. | `AUTH-01` ; annulation : décision 2026-12-20 |
| R9 | Le canal est l'un des canaux actifs pour le pays, paramétrés en base. S'il y en a deux, le visiteur choisit ; le SMS est proposé d'office. | WhatsApp inactif au Cameroun : seul le SMS est proposé. | `AUTH-01` ; décision 2026-12-20 |
| R10 | La réponse est la même, que le numéro ait déjà un compte ou non. | Numéro inconnu ou connu : même écran « code envoyé ». | décision 2026-12-20 (ne pas révéler qui est inscrit) |
| R11 | Si l'envoi a certainement échoué, le visiteur le sait tout de suite, et la demande ratée ne compte ni dans le délai de 60 s ni dans les limites. Si on ne sait pas si le message est parti, le code est gardé et compté (UC-111 R3). | Fournisseur en panne franche : message d'échec, nouvel essai possible aussitôt. Réponse trop lente : saisie du code proposée, renvoi après 60 s. | décision 2026-12-20, précisée le 2026-12-26 |
| R12 | Le texte du message envoyé est dans la langue choisie par le visiteur. | Interface en anglais : SMS en anglais. | PRD §6 (`.resx` pour les SMS) |

## Ce que l'écran dit en cas de refus

| Cas | Pourquoi | Quoi faire ensuite |
|---|---|---|
| Numéro invalide (R2) | le numéro ne correspond pas au format du pays choisi | vérifier le numéro ou le pays, puis réessayer |
| Pays absent de la liste (R1) | le service n'est pas encore ouvert dans ce pays | revenir plus tard |
| Conditions non acceptées (R3) | l'accord est nécessaire pour créer ou ouvrir un compte | lire et accepter les conditions |
| Numéro bloqué (R4) | trop de codes faux ont été saisis | attendre la fin du délai (temps restant affiché) |
| Renvoi trop tôt (R5) | un code vient d'être envoyé | attendre la fin du compte à rebours (secondes restantes affichées) |
| Trop de demandes (R6, R7) | trop de codes demandés en une heure | réessayer plus tard (délai affiché) |
| Envoi impossible (R11) | le SMS ou le message WhatsApp n'a pas pu partir | réessayer, ou choisir l'autre canal s'il est proposé |
| Réseau coupé sur le téléphone | la demande n'a pas atteint le service | vérifier la connexion ; le numéro reste saisi, la demande repart d'un geste |

## Déroulement

1. Le visiteur choisit son pays (R1), saisit son numéro (R2), choisit le canal si deux sont proposés (R9) et accepte les conditions (R3).
2. Il demande le code.
3. Le service vérifie le blocage (R4), le délai de renvoi (R5) et les limites (R6, R7).
4. Le code part (R8, R12). Le visiteur arrive sur la saisie du code, avec le numéro masqué en partie et le compte à rebours de renvoi.

## Étapes de l'objet

| Étape | Demandée par | Confirmée par | Possible depuis | Informations à garder |
|---|---|---|---|---|
| Code envoyé | visiteur | fournisseur SMS ou WhatsApp (accepté pour envoi) | aucune, ou code précédent de plus de 60 s | numéro E.164, pays, canal, langue, appareil, heure d'envoi, fin de validité |
| Code remplacé | visiteur (renvoi) | service | code envoyé | heure du remplacement |

Les étapes « utilisé », « expiré » et « épuisé » sont décrites dans UC-003.

## Pays et langue

Varient par pays, paramétrés en base : la liste des pays actifs, l'indicatif, le format du numéro, les canaux actifs. Ne varient pas : 6 chiffres, 5 minutes, 60 s, 3 tentatives, 15 minutes, 5 codes par numéro et 10 par appareil par heure. Le texte du message suit la langue choisie.

## Scénarios

**S1 (R2) : numéro invalide**
- Étant donné le Cameroun choisi et un numéro trop court
- Quand le visiteur demande le code
- Alors la demande est refusée, aucun message ne part, le numéro reste affiché

**S2 (R1) : pays inactif**
- Étant donné un pays désactivé en base
- Quand le visiteur ouvre la liste des pays
- Alors ce pays n'y figure pas

**S3 (R3) : conditions non acceptées**
- Étant donné un numéro valide et les conditions non acceptées
- Quand le visiteur demande le code
- Alors la demande est refusée et aucun message ne part

**S4 (R8, R9) : code envoyé par SMS**
- Étant donné un numéro valide du Cameroun, SMS seul canal actif, conditions acceptées
- Quand le visiteur demande le code
- Alors un code de 6 chiffres part par SMS et l'écran de saisie s'affiche

**S5 (R5) : renvoi juste avant 60 s**
- Étant donné un code envoyé il y a 59 s
- Quand le visiteur demande un nouveau code
- Alors la demande est refusée et l'écran indique 1 s restante

**S6 (R5, R8) : renvoi à 60 s**
- Étant donné un code A envoyé il y a 60 s
- Quand le visiteur demande un nouveau code
- Alors un code B part et le code A n'est plus accepté

**S7 (R4) : numéro bloqué, juste avant et à la fin du délai**
- Étant donné un numéro bloqué à 10 h 00
- Quand le visiteur demande un code à 10 h 14 min 59 s
- Alors la demande est refusée avec le temps restant
- Et à 10 h 15 min 00 s, la même demande est acceptée

**S8 (R6) : 5e et 6e code d'un numéro**
- Étant donné 4 codes envoyés à ce numéro depuis 10 h 00
- Quand le visiteur en demande un 5e à 10 h 40, puis un 6e à 10 h 50
- Alors le 5e part et le 6e est refusé avec le délai restant

**S9 (R6) : la fenêtre glisse**
- Étant donné 5 codes envoyés, le premier à 10 h 00
- Quand le visiteur demande un code à 11 h 00 min 00 s
- Alors le code part

**S10 (R7) : limite par appareil**
- Étant donné un appareil qui a obtenu 10 codes dans l'heure pour 10 numéros différents
- Quand il demande un code pour un 11e numéro
- Alors la demande est refusée et aucun message ne part

**S11 (R10) : même réponse pour un numéro connu ou inconnu**
- Étant donné deux numéros valides, l'un avec un compte, l'autre sans
- Quand le visiteur demande un code pour chacun
- Alors les deux réponses sont identiques

**S12 (R11) : fournisseur en panne**
- Étant donné le fournisseur SMS indisponible
- Quand le visiteur demande le code
- Alors il voit que l'envoi a échoué et peut réessayer tout de suite, sans attendre 60 s

**S13 (R12) : message dans la langue choisie**
- Étant donné l'interface en anglais
- Quand le code part
- Alors le texte du message est en anglais

**S14 (R5) : double appui**
- Étant donné un visiteur qui touche deux fois de suite la demande de code
- Quand les deux demandes arrivent
- Alors un seul code part

## Hors périmètre

- La vérification du code et la création du compte (UC-003).
- La connexion Google (UC-004).
- La saisie facultative du code parrain sur cet écran : retenue sur le téléphone, transmise à la création du compte (UC-003, UC-004).
- Le changement de numéro d'un compte : absent du PRD.

## Questions ouvertes

| Question | Recommandation | Réponse du user |
|---|---|---|
| SMS ou WhatsApp : qui choisit ? | Canaux actifs paramétrés par pays ; le visiteur choisit s'il y en a deux ; SMS par défaut. | Recommandation retenue par défaut (2026-12-20), à revoir si besoin |
| Seuils de limitation : combien de codes par numéro et par appareil, sur quelle durée ? | 5 codes par numéro par heure et 10 par appareil par heure. | Décision du user (2026-12-20) : 5 par numéro et par heure, 10 par appareil et par heure |
| Le consentement explicite (PRD §7) se donne-t-il ici, avant l'envoi du code ? | Oui : acceptation des conditions et de la politique de données avant la première demande de code. Textes à fournir. | Recommandation retenue par défaut (2026-12-20), à revoir si besoin |
| Le pays de l'indicatif est-il forcément le pays du compte ? | Oui au MVP ; modifiable ensuite dans le profil (UC-007). | Recommandation retenue par défaut (2026-12-20), à revoir si besoin |
| Qu'est-ce qu'un « appareil » pour R7 ? | À fixer à la conception (adresse réseau, identifiant du téléphone, ou les deux). Ne change pas la règle. | |

---

# Partie 2 : conception (`backend-architecture`)

**Statut** : conception proposée le 2026-12-20, en attente de l'accord du user. Le commun (tables, cookies, options, outbox, lots, contrat du front) est dans `docs/use-cases/UC-001-006-identity-conception-commune.md`. Lot de construction : **1** (pays, `IOtpSender`) puis **2** (le cas d'usage).

**Appareil (réponse à la question ouverte R7)** : un identifiant d'appareil généré par le backend (UUID v7), posé dans le cookie HttpOnly `cvia_device`, et les codes **envoyés** comptés en base par appareil. Pas l'adresse IP seule : au Cameroun, beaucoup d'abonnés mobiles partagent une même IP (CGNAT). Un limiteur par IP, plus large (30 par heure, option), protège en plus contre l'abus.

## Agrégat

- `Country` (lecture) : `EnsureAvailable()`, `ParsePhoneNumber(national)`, `EnsureChannel(channel)`.
- Service de domaine `OneTimeCodeIssuance.Issue(history, policy, now, …)` : R4, R5, R6, R7, puis création du `OneTimeCode`. `history` = codes du numéro et de l'appareil sur la fenêtre, chargés **sous le verrou du numéro** (`pg_advisory_xact_lock` sur l'empreinte), ce qui sérialise un double appui (S14).
- Agrégat `OneTimeCode` : écrit avant l'envoi et retiré si le message n'est certainement pas parti (UC-111). Le code précédent est « remplacé » par déduction : seul le dernier code d'un numéro est vérifié (R8).
- `Consent.Give(termsVersion, currentVersion, now)` : R3.

| Règle | Place | Erreur |
|---|---|---|
| R1 | `Country.EnsureAvailable` (+ `GET /countries` ne liste que les actifs) | 422 `COUNTRY_NOT_AVAILABLE` |
| R2 | `Country.ParsePhoneNumber` (longueur du pays, en base) | 422 `PHONE_NUMBER_INVALID` |
| R3 | `Consent.Give` (version en vigueur : option `Identity:Consent:TermsVersion`) | 422 `TERMS_NOT_ACCEPTED` |
| R4 | `OneTimeCodeIssuance` : dernier code épuisé (3 rejets) et `now < 3e rejet + 15 min` | 422 `PHONE_NUMBER_LOCKED` + `retryAfterSeconds` |
| R5 | `OneTimeCodeIssuance` : `now - dernier envoi < 60 s` | 422 `OTP_RESEND_TOO_EARLY` + `retryAfterSeconds` |
| R6 (changée à l'audit sécurité, I2) | `OneTimeCodeIssuance` : **5 codes par couple (numéro, appareil)** avec `sent_at > now - 60 min`, puis un **plafond global par numéro** (`Identity:Otp:MaxCodesPerNumber`, 10 par heure, tous appareils). Un tiers ne peut donc plus épuiser les 5 demandes du vrai appareil ; le plafond global reste un blocage possible, borné à 10 demandes par heure | 422 `OTP_TOO_MANY_REQUESTS` + `retryAfterSeconds` (plus ancien envoi + 60 min - now) |
| R7 | `OneTimeCodeIssuance` : 10 codes avec `sent_at > now - 60 min` pour l'appareil | 422 `OTP_TOO_MANY_REQUESTS` + `retryAfterSeconds` |
| R8 | `OneTimeCode` : 6 chiffres (`IOneTimeCodeGenerator`), `expires_at = sent_at + 300 s` ; seul le dernier code est vérifié | |
| R9 | `Country.EnsureChannel` (canaux actifs en base) | 422 `OTP_CHANNEL_UNAVAILABLE` |
| R10 | handler : il ne cherche **jamais** de compte ; la réponse ne dépend que du code envoyé | |
| R11 | Code écrit et validé, puis `IOtpSender` appelé **hors transaction** (UC-111) : un échec certain lève `OtpDeliveryFailed` et le code est retiré (rien n'est compté, pas de délai de 60 s) ; dans le doute il reste | 503 `OTP_DELIVERY_FAILED` |
| UC-111 R4, R7 | Budget du pays (`OtpSendBudget`) et 20 codes par numéro sur 24 h | 429 `OTP_DAILY_BUDGET_REACHED`, 422 `OTP_TOO_MANY_REQUESTS` |
| R12 | `OtpMessage.Language` = `uiLanguage` de la demande ; texte tiré de `OtpMessages.resx` / `.en.resx` | |

## Tables

`one_time_codes` (7), `one_time_code_contexts` (5), `one_time_code_states` (5), `one_time_code_completed_steps` (5), `countries` (6, lot 1). Détail des colonnes et des index : conception commune §3. Ce cas d'usage écrit une ligne dans `one_time_codes` et une dans `one_time_code_contexts` (pays, canal, langue, version des conditions, relus par UC-003). Aucune vérification n'est écrite ici.

## Contrat

`GET /api/v1/countries` : `AllowAnonymous` (donnée de référence publique), `Cache-Control: public, max-age=3600`.

- `Response` 200 : `CountryResponse[]` `{ code, dialCode ("+237"), nationalNumberLength, otpChannels (["sms"]), defaultLanguage }`, pays actifs seulement, triés par `code`.

`POST /api/v1/auth/otp/request` : `AllowAnonymous` (visiteur non connecté), limiteur `otp-ip`, en-tête `X-CvIa-Request: 1` requis.

- `Request` (`RequestOtpCodeRequest`) : `countryCode` (`^[A-Z]{2}$`), `nationalNumber` (`^[0-9]{4,15}$`), `channel` (`sms` | `whatsapp`), `uiLanguage` (`fr` | `en`), `termsVersion` (1 à 32 caractères). Tous requis. Aucun id envoyé : l'id du code et celui de l'appareil sont générés par le backend.
- `Response` 200 (`RequestOtpCodeResponse`) : `{ channel, expiresInSeconds: 300, resendAfterSeconds: 60 }`. Durées relatives, insensibles à l'horloge du téléphone. Aucun id, aucun indice sur l'existence d'un compte (R10).
- Cookie : `cvia_device` posé s'il manquait, **seulement sur un succès** (un refus ne pose rien).
- `Idempotency-Key` : non (ni crédit ni paiement ; le double appui est traité par le verrou et R5).
- Erreurs : 400 (validation), 403 `CSRF_HEADER_MISSING`, 422 (tableau ci-dessus), 429 `TOO_MANY_REQUESTS` (limiteur IP), 503 `OTP_DELIVERY_FAILED`.

Déroulement du handler `RequestOtpCodeHandler` : pays → numéro → canal → consentement → empreinte du numéro → historique sous verrou → `OneTimeCodeIssuance.Issue` → code généré et haché (`IIdentityHasher.HashCode`) → `Save` → `IOtpSender.Send` → `Response`. Le code en clair ne vit qu'en mémoire, le temps de l'envoi. Ni le code ni le numéro ne sont journalisés.

## Crédits

Sans objet (0 crédit).

## Tâche de fond

Sans objet : l'envoi se fait pendant la requête, entre deux transactions (UC-111).

## Ports externes

| Port | Adapter prévu | En cas de panne |
|---|---|---|
| `IOtpSender` | `WhatsAppOtpSender` (Meta, UC-111) ; `SmtpOtpSender` (MailKit → Mailpit) en Development et Test seulement | `OtpDeliveryFailed` (503) si le message n'est certainement pas parti, code retiré, nouvel essai possible aussitôt (R11) |
| `IOneTimeCodeGenerator`, `IIdentityHasher` | `RandomOneTimeCodeGenerator`, `HmacIdentityHasher` | sans objet |

## Lectures

| Query | Tables lues | Moyen |
|---|---|---|
| `ListActiveCountries` | 1 (`countries`) | LINQ EF Core, `AsNoTracking` |

## Événements

Aucun : un code envoyé n'intéresse aucun autre module.

## Pas d'écriture

1. (Lot 1) `countries` + seed + `GET /countries` (test E2E d'abord), `IOtpSender` + `SmtpOtpSender` (test d'intégration contre un conteneur Mailpit), garde Production.
2. (Lot 2) VO `PhoneNumber`, `UiLanguage`, `OtpChannel`, `Consent`, `OtpPolicy` ; `Country` domaine : tests unitaires R1, R2, R3, R9.
3. `OneTimeCodeIssuance` et `OneTimeCode` : tests unitaires R4 à R8 avec les bornes de S5 à S10.
4. `IOneTimeCodeRepository` (verrou consultatif, historique) + tables + migration `OneTimeCodes` : tests d'intégration (S14 : deux demandes simultanées, un seul code).
5. `RequestOtpCodeHandler` avec fakes (`InMemoryOneTimeCodeRepository`, `RecordingOtpSender`, `FakeTimeProvider`) : S4, S12, S13.
6. Endpoint, cookie `cvia_device`, limiteur `otp-ip` : E2E S1, S3, S4, S11 (réponses identiques), S12 (503 puis nouvel essai accepté), en-tête CSRF absent.

## Questions techniques

Voir la conception commune §15 : **Q2** (version des conditions, bloquante pour ce lot), Q3 (pays actifs du seed), Q7 (seuils du limiteur IP), Q8 (conservation des codes).
