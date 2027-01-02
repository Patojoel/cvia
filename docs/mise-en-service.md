# Mise en service : ce qu'il reste à brancher

État au 2026-12-25, relevé dans le code. Les clés vivent dans `dotnet user-secrets` en local et dans le coffre de l'hébergeur ailleurs, jamais dans un fichier commité. Une clé `A:B` s'écrit `A__B` en variable d'environnement.

## Bloquant : sans eux, l'API ne démarre pas ou personne ne peut payer

| Service | État dans le code | À faire | Configuration |
|---|---|---|---|
| **WhatsApp** (codes de connexion, UC-111) | adaptateur Meta Cloud API écrit, **jamais essayé avec un vrai compte**. Hors `Development` et `Test`, l'API ne démarre qu'avec lui, ou avec l'envoi fermé exprès (`Identity:Otp:Sender = Closed`, UC-111 R9) | créer le compte Meta, le numéro et le modèle, puis un essai sur de vrais téléphones ; voir « WhatsApp » | `Identity:Otp:Sender`, `Identity:Otp:WhatsApp:*` |
| **Mobile Money** (MTN, Orange) | adaptateur **Notch Pay** écrit et essayé au bac à sable. Sans ses deux clés, payer répond « indisponible » | compte Notch Pay validé, clés réelles, webhook déclaré, un vrai paiement de petit montant avant l'ouverture | `Billing:Payments:NotchPay:PublicKey`, `:WebhookSecret` |
| **Carte bancaire** | **rien n'est écrit** : seuls MTN et Orange existent (`PaymentMethod`). PAY-01 la demande « selon le pays » | choisir un agrégateur qui la propose ; ajouter le moyen, la page de paiement du fournisseur et le retour vers l'application | |
| **Google** (connexion) | écrit et testé. Hors `Development` et `Test`, l'API **refuse de démarrer** sans identifiants | créer l'identifiant OAuth dans la console Google, avec l'adresse de retour en https | `Google:ClientId`, `Google:ClientSecret`, `Google:RedirectUri` |
| **Hébergement et domaine** | serveur Contabo préparé le 2027-01-02, essai complet réussi dessus avec de fausses clés ; domaine `makebestcv.com` chez Cloudflare, pipeline GitHub écrit | créer le tunnel et suivre `docs/installation-serveur.md` | `deploy/.env`, `deploy/api.env`, sur le serveur seulement ; voir « Réglages de production » |

### Notch Pay

| Clé | Valeur |
|---|---|
| `Billing:Payments:NotchPay:PublicKey` | la clé publique. La clé privée ne sert pas |
| `Billing:Payments:NotchPay:WebhookSecret` | la clé de hachage des webhooks |
| `Billing:Payments:NotchPay:BaseUrl` | facultatif, `https://api.notchpay.co` par défaut |

- Les deux clés vont ensemble : une seule, l'API refuse de démarrer.
- Aucune espace ni saut de ligne dans les clés.
- `Development` et `Test` : clés de test seulement (`pk_test.`, `hsk_test.`). `Staging` : les deux. `Production` : la clé publique commence par `pk.` ou `pk_live.`, la clé de hachage par `hsk.` ou `hsk_live.` (**à vérifier avec la vraie clé** : ces préfixes n'ont pas été vus), `BaseUrl` vise `api.notchpay.co`, et une transaction d'essai ne crédite jamais.
- Surveiller dans les journaux le message « encaissé sans crédit » (niveau `Error`) : le support corrige par l'ajustement de crédits (UC-076).
- Adresse du webhook à déclarer chez Notch Pay : `https://<domaine>/api/v1/webhooks/payments/notchpay`. En local, sans adresse publique, la relance confirme le paiement.
- Événements à cocher : `payment.complete`, `payment.failed`, `payment.canceled`, `payment.expired`, et celui du remboursement si Notch Pay le propose (sans lui, un remboursement ne lève aucune alerte chez nous). À la déclaration, Notch Pay envoie un contrôle non signé (`verification.test`) : l'API y répond 200. Les messages sont signés avec la clé de hachage du compte (vérifié au bac à sable le 2026-12-27).
- Essayer le webhook en local : `ngrok http 5180 --traffic-policy-file ngrok-notchpay.yml` depuis `backend/` (seul le webhook est joignable), et lancer l'API avec `Billing__Payments__PollAfterSeconds=300` pour que la relance ne confirme pas avant lui. Numéros d'essai : `670000000` réussit, `670000002` échoue. Un vrai numéro est refusé au débit par le bac à sable (cause probable, non vérifiée).
- **Autres pays** (UC-115). Lu sur l'API de Notch Pay le 2026-12-28 : sur 40 canaux, seuls MTN et Orange au Cameroun sont actifs. La Côte d'Ivoire, le Sénégal, le Bénin et le Burkina Faso sont préparés et **fermés** : opérateurs, francs CFA (XOF), packs aux prix du Cameroun. Pour en ouvrir un :
  1. demander à Notch Pay d'activer ses opérateurs sur le compte ;
  2. relire ses prix, puis ouvrir ses moyens de paiement dans l'espace d'administration (refusé tant que Notch Pay ne les dit pas actifs) ;
  3. faire un vrai paiement de petit montant avec un numéro de ce pays : rien n'a pu être essayé en XOF ;
  4. ouvrir l'inscription : `countries.is_active` à `true`, par migration. Dans la même, passer `otp_channels` de `sms` à `whatsapp` pour la Côte d'Ivoire et le Sénégal : aucun service de SMS n'est prévu.
  Le Ghana, le Nigeria et la RD Congo ne sont pas préparés : leur monnaie a des décimales, et la façon dont Notch Pay les compte ne se vérifie pas tant que leurs canaux sont inactifs. Le Gabon, le Congo, le Tchad et la Centrafrique n'ont qu'un canal commun, inactif lui aussi.
- La migration `NotchPayForCameroon` choisit `notchpay`. Un développeur sans clés peut remettre le simulateur, sur sa base locale seulement :

```sql
UPDATE payment_methods SET provider = 'simulator' WHERE country_code = 'CM';
```

### WhatsApp

État : **code écrit, jamais testé avec un vrai compte**. Les tests simulent Meta. Les écrans de Meta changent : vérifier chaque étape dans leur documentation.

Chez Meta :

1. Créer un compte Meta Business (portefeuille d'entreprise).
2. Créer une application sur `developers.facebook.com`, de type « Business », et lui ajouter le produit WhatsApp.
3. Ajouter un **numéro dédié** au compte WhatsApp Business : un numéro qui ne sert pas déjà dans l'application WhatsApp. Noter son « Phone number ID » (ce n'est pas le numéro).
4. Dans les paramètres de l'entreprise, créer un **utilisateur système** de rôle « **Employé** » (pas « Administrateur »), lui donner accès à l'application et à **ce seul compte WhatsApp**, puis générer un **jeton permanent** avec la **seule** permission `whatsapp_business_messaging`.
5. **Activer le numéro par l'API** (étape obligatoire pour un vrai numéro, que WhatsApp Manager ne fait pas) : `POST /{PhoneNumberId}/register` avec un **PIN à 6 chiffres**, à garder dans le coffre. Sans cela, l'envoi répond l'erreur **133010**.

   ```bash
   # zsh : le jeton et le PIN ne s'affichent pas et n'entrent ni dans l'historique ni dans la liste des processus.
   read -rs "TOKEN?Jeton WhatsApp : "; echo
   read -rs "PIN?PIN a 6 chiffres : "; echo
   printf 'Authorization: Bearer %s' "$TOKEN" | curl -sS -H @- -H 'Content-Type: application/json' \
     -d @<(printf '{"messaging_product":"whatsapp","pin":"%s"}' "$PIN") \
     "https://graph.facebook.com/<version>/<PhoneNumberId>/register"
   unset TOKEN PIN
   ```

   Non vérifié : cet appel peut demander plus que la permission `whatsapp_business_messaging`. S'il est refusé pour ce motif, utiliser le jeton temporaire du tableau de bord pour lui seul, sans élargir le jeton de l'API.

6. Créer un modèle de catégorie « **authentification** », avec le bouton « **copier le code** », dans les langues `fr` et `en_US`, et attendre son approbation. Options : `add_security_recommendation: true`, `code_expiration_minutes: 5`, `message_send_ttl_seconds: 300` (un code qui ne peut plus servir n'est pas livré).
7. Faire **vérifier l'entreprise** : sans cela, Meta limite l'envoi à 250 destinataires par 24 heures.
8. Ajouter un moyen de paiement au compte WhatsApp Business : chaque message d'authentification est facturé.

**Essai du 2026-12-27** (compte WhatsApp de test, entreprise non vérifiée) : Meta **refuse la création du modèle « authentification »** (HTTP 400, code 10, sous-code 2388185, « Ce compte WhatsApp Business n'a pas l'autorisation de créer un modèle de message »). Le jeton avait le droit `whatsapp_business_management`. Sa documentation n'explique pas ce refus ; d'autres développeurs l'attribuent à l'entreprise non vérifiée, parfois à un compte trop récent. Donc :

- faire l'étape 7 (vérification de l'entreprise) **avant** l'étape 6 ;
- prévoir que le refus peut durer après la vérification : écrire alors au support de Meta ;
- ne pas envoyer le code par un modèle d'une autre catégorie : Meta impose « authentification » pour les codes, et le compte risque d'être bloqué ;
- toujours inconnu : si le numéro de test peut envoyer ce modèle.

Le modèle `hello_world` de Meta n'a **pas de paramètres** : il sert à vérifier le compte avec `curl`, **pas** avec notre adaptateur.

```bash
read -rs "TOKEN?Jeton WhatsApp : "; echo
printf 'Authorization: Bearer %s' "$TOKEN" | curl -sS -H @- -H 'Content-Type: application/json' \
  -d '{"messaging_product":"whatsapp","to":"<votre numéro, indicatif compris>","type":"template","template":{"name":"hello_world","language":{"code":"en_US"}}}' \
  "https://graph.facebook.com/<version>/<PhoneNumberId>/messages"
unset TOKEN
```

| Clé | Valeur |
|---|---|
| `Identity:Otp:Sender` | `WhatsApp` |
| `Identity:Otp:WhatsApp:PhoneNumberId` | identifiant du numéro, en chiffres |
| `Identity:Otp:WhatsApp:AccessToken` | jeton de l'utilisateur système (**secret**) |
| `Identity:Otp:WhatsApp:ApiVersion` | version de l'API Graph, de la forme `v27.0`, celle des exemples récents de Meta (prendre la version courante) |
| `Identity:Otp:WhatsApp:TemplateName` | nom du modèle approuvé |
| `Identity:Otp:WhatsApp:LanguageFr`, `:LanguageEn` | facultatifs, `fr` et `en_US` par défaut ; les codes de langue du modèle |
| `Identity:Otp:DailyBudgetPerCountry` | **obligatoire** avec WhatsApp : codes envoyés par pays sur 24 heures, sous le quota accordé par Meta |
| `Identity:Otp:MaxCodesPerNumberPerDay`, `RateLimiting:OtpRequestsPerIpPerDay` | facultatifs, 20 et 300 par défaut |

```bash
cd backend
dotnet user-secrets --project src/CvIa.Api set "Identity:Otp:Sender" "WhatsApp"
dotnet user-secrets --project src/CvIa.Api set "Identity:Otp:WhatsApp:PhoneNumberId" "<identifiant du numéro>"
dotnet user-secrets --project src/CvIa.Api set "Identity:Otp:WhatsApp:ApiVersion" "<version>"
dotnet user-secrets --project src/CvIa.Api set "Identity:Otp:WhatsApp:TemplateName" "<nom du modèle>"
dotnet user-secrets --project src/CvIa.Api set "Identity:Otp:DailyBudgetPerCountry" "50"

# Le jeton se saisit sans s'afficher et sans entrer dans l'historique du terminal (zsh).
read -rs "TOKEN?Jeton WhatsApp : "; echo
printf '{"Identity:Otp:WhatsApp:AccessToken":"%s"}' "$TOKEN" | dotnet user-secrets --project src/CvIa.Api set
unset TOKEN
```

**Remplacer ou révoquer le jeton** : générer un nouveau jeton pour le même utilisateur système, le régler dans le coffre, redémarrer l'API, vérifier un envoi, puis **révoquer l'ancien** (paramètres de l'entreprise, utilisateur système). Jeton exposé : le révoquer **d'abord**, puis le remplacer, et regarder les envois et la facture.

**Premier essai** : API **non exposée** sur Internet, **vos propres téléphones** seulement, `DailyBudgetPerCountry` à **50**.

- Surveiller au niveau `Error` : « envoi du code refusé » (jeton, modèle, compte, paiement ou quota) « demandes ordinaires refusées » et « budget d'envoi sur 24 heures atteint » ; les refus de l'e-mail sortent aussi au niveau `Error` (« SMTP : envoi refusé », codes seuls) ; au niveau `Warning` : « envoi du code incertain » et « la moitié du budget ». Les alertes de budget sortent une fois par heure au plus et par pays.
- Un numéro qui n'est pas sur WhatsApp n'est pas signalé (webhook d'état de Meta reporté) : Google reste l'autre moyen.
- Les autres pays gardent le canal `sms` en base : avant d'en ouvrir un, passer son canal à `whatsapp` par une migration.

### E-mail (Brevo)

Choisi le 2026-12-26. Rien à coder : ce sont les clés SMTP existantes.

| Clé | Valeur |
|---|---|
| `Smtp:Host` | `smtp-relay.brevo.com` |
| `Smtp:Port` | `587` |
| `Smtp:UseTls` | `true` |
| `Smtp:Username` | l'identifiant SMTP affiché par Brevo |
| `Smtp:Password` | la clé SMTP (**secret**) |
| `Smtp:From` | `CV IA <adresse du domaine vérifié>` |

Vérifier le domaine chez Brevo et publier les enregistrements demandés (code Brevo, DKIM, DMARC) avant le premier envoi. Une adresse gratuite (Gmail, Yahoo) ne convient pas aux vrais utilisateurs : Brevo remplace l'adresse affichée par une des siennes. Elle suffit pour un essai, une fois validée par le code à 6 chiffres que Brevo envoie.

**Adresses IP autorisées** : Brevo refuse une adresse IP inconnue (`525 5.7.1 Unauthorized IP address`, vu le 2026-12-26 depuis le poste de développement). L'ajouter dans Paramètres > Sécurité > IP autorisées. Si elle figure aussi dans la liste des adresses non autorisées, l'en retirer. L'adresse IP de sortie du serveur devra y être **avant le déploiement**, sinon aucun e-mail ne part.

**Essai réel du 2026-12-27** (un e-mail de confirmation, par le code de l'application, depuis un poste de développement) : accepté par Brevo en 7,8 s. Deux défauts trouvés et corrigés :

- le certificat de Brevo vient de Let's Encrypt, dont macOS ne sait pas dire s'il est révoqué : l'envoi était refusé. Cette seule réponse manquante est maintenant tolérée ; un certificat révoqué, périmé, inconnu ou d'un autre nom reste refusé ;
- la première connexion chiffrée prend de 4 à 7 s : le délai passe de 5 à 10 s. À mesurer de nouveau depuis le serveur.

Une connexion chiffrée impossible donne maintenant 503 et une ligne « SMTP : envoi impossible » au journal, au lieu d'une erreur 500.

En local, garder Mailpit : tant que `Identity:Otp:Sender` vaut `Smtp`, les codes partent vers une adresse fictive, que Brevo compterait comme des rejets.

## Nécessaire pour que tout marche

| Service | État dans le code | À faire | Configuration |
|---|---|---|---|
| **IA (Gemini)** | branché. Sans clé, les actions IA répondent « indisponible » | passer à une clé **payante** : avec l'offre gratuite, trois adaptations de CV en même temps dépassent le quota par minute (essai du 2026-12-25), et la retouche de photo est refusée ; les tarifs de `gemini-3.5-flash-lite` et `gemini-3.1-flash-image` sont posés au 2026-12-01 (migration `JobSourceTrials`) : à comparer à la page des tarifs de Google, et à ajouter par migration pour tout autre modèle, sinon le tableau des coûts affiche « inconnu » | `Ai:Gemini:ApiKey`, `Ai:Gemini:Model`, `Ai:Gemini:ImageModel` |
| **E-mail (SMTP)** | écrit (confirmation d'adresse, alertes). Mailpit en local. TLS exigé hors développement | Brevo, choisi le 2026-12-26 : domaine à vérifier (SPF, DKIM, DMARC), voir « E-mail (Brevo) » | `Smtp:Host`, `Smtp:Port`, `Smtp:UseTls`, `Smtp:From`, `Smtp:Username`, `Smtp:Password` |
| **Notifications du téléphone** | écrit. Sans clés, l'e-mail prend le relais | créer les clés : `npx web-push generate-vapid-keys`, puis essayer sur un vrai téléphone | `Push:PublicKey`, `Push:PrivateKey`, `Push:Subject` |
| **Recherche d'offres (Apify)** | branché. Sans jeton, la recherche est cachée. Trois outils par recherche (Google, LinkedIn, JobsPipe), 0,05 $ au plus par outil ; mesuré : de 0,01 à 0,03 $ pour 10 offres, le double pour 20. Plafond en dollars (UC-121 R10) : la plus petite de la limite annoncée par Apify et de 5 $, relue toutes les heures et après chaque recherche, 0,15 $ comptés par recherche pas encore lue ; épuisée ou inconnue, la recherche est fermée ; épuisée, l'écran dit la date de réouverture. « Chercher ailleurs » (compléter une recherche de notre base) dépense le même budget : appliquer la migration `JobSearchCompletion`. Les alertes ne l'appellent plus (UC-121 A1) : elles lisent notre base après la nuit, tout le budget reste aux recherches payées. Par compte : 3 recherches vides ou en cours sur 24 heures, 10 vides sur 30 jours | rester sur l'offre **gratuite** (décision du user, 2026-12-30 : aucun abonnement) : elle s'arrête à 5 $ par mois et à 5 outils en même temps (une recherche en prend 3), donc laisser `MonthlyBudgetUsd` à 5 ; appliquer la migration `ProviderBudgets` ; créer un compte dédié et un **nouveau jeton** (l'actuel est passé dans une conversation), figer la version des outils ; avis juridique avant l'ouverture au public (annonces lues par Google et LinkedIn) | `JobSearch:Apify:Token`, `JobSearch:Apify:MonthlyBudgetUsd`, `JobSearch:Apify:MaxParallelRuns` |
| **Annonces déjà données (notre base)** | écrit : compte gratuit, achat des offres et annonces obtenues | après la migration `ObtainedAndEmptySearches`, lancer une fois `catalog backfill-obtained` sur le serveur (relançable sans doubler ; il affiche le nombre ajouté et le nombre sauté faute de pays) | `RateLimiting:JobSearchCountsPerUserPerHour` (60) |
| **Lecture des sites d'emploi (notre base)** | écrit : contrôle des sources, robots.txt, essai, activation, passage de nuit (de 0 h à 5 h, `Africa/Douala`). Réglages `JobCatalog:` `TimeZone`, `StartHour`, `EndHour`, `MaxParallelSites` (4), `DefaultDelaySeconds` (5), `MaxAiReadingsPerNight` (300), `MaxSourceMinutes` (60). Appliquer la migration `NightPass` ; une API laissée allumée avec un contact et des sources actives lit les sites la nuit. Sans adresse de contact, aucun site n'est lu (`503 JOB_SITE_READING_OFF`), le reste marche | une adresse e-mail du service (ou une page https), que **chaque site lira** dans le nom `CvIaJobReader/1.0 (+contact)` ; en local dans les user-secrets ; appliquer les migrations `JobSourceControl` et `Trades`, puis lancer une fois `catalog seed-trades` (la liste des métiers, relançable sans doubler) ; appliquer aussi `JobSourceTrials`. Attente entre deux pages d'un site qui n'en demande pas : 5 secondes (`JobCatalog:DefaultDelaySeconds`). Un essai dure 3 minutes au plus et le service en fait 100 par jour. `Ai:EnableScriptedAssistant` à `true` hors `Development` et `Test` fait refuser le démarrage | `JobCatalog:Contact`, `JobCatalog:DefaultDelaySeconds`, `JobCatalog:TrialMaxSeconds`, `JobCatalog:MaxTrialsPerDay`, `JobCatalog:MinActiveSources` (5), `JobCatalog:MinOpenPostings` (100 : seuils d'un pays « prêt ») |

### Ouvrir un premier pays (notre base d'annonces)

À faire une fois par pays, dans cet ordre. Rien n'est lu sur un site avant l'étape 4.

1. Passer les migrations, puis sur le serveur : `catalog seed-trades` (les métiers), puis `catalog backfill-obtained` (les offres déjà données).
2. Donner l'adresse de contact, `JobCatalog:Contact` : chaque site la lira. Sans elle, aucun site n'est ouvert.
3. Dans l'administration, « Sources d'offres », choisir le pays et importer sa liste (`offersexcel/<continent>/`). Toutes les sources arrivent « À contrôler ».
4. Pour chaque site : vérifier l'adresse de sa liste d'offres, lire son robots.txt (un bouton), **lire soi-même ses conditions d'utilisation** et les noter, puis lancer un essai (environ 4 FCFA). Un site qui refuse les robots ne s'active pas.
5. Activer au moins 5 sites. Ils sont lus la nuit suivante, de 0 h à 5 h. `catalog night --now`, qui lance une nuit tout de suite, ne marche qu'en développement : sur un serveur, elle répond `not_here`.
6. Le pays passe « prêt » tout seul à 5 sites actifs et 100 annonces ouvertes. Avant cela, la recherche y passe par Apify, comme aujourd'hui.
7. Chaque matin la première semaine : lire le rapport (sites en panne, annonces nouvelles, dépense d'IA) et comparer la dépense au plafond de 300 annonces par nuit, environ 210 FCFA.

## Prévu par le PRD, pas encore écrit

| Service | Aujourd'hui | Quand |
|---|---|---|
| **Stockage de fichiers** (compatible S3) | les photos et les images de portfolio sont dans PostgreSQL | quand la base grossit ; rien ne bloque la bêta |
| **Redis** | présent dans `compose.yml`, aucun code ne s'en sert : limites de débit en mémoire | avant une deuxième instance de l'API |
| **Suivi des erreurs** (Sentry, OpenTelemetry) | journaux Serilog seulement | avant la bêta : sans lui, une panne se découvre par les candidats |

## Réglages de production

| Clé | Valeur |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `ConnectionStrings:CvIa` | la base ; le compte PostgreSQL de l'API ne doit pas pouvoir modifier `admin_audit_entries` ni `admin_audit_changes` |
| `Jwt:SigningKey`, `Identity:Secrets:HashingKey` | deux clés différentes : `openssl rand -base64 32`. La seconde **ne change jamais** |
| `Jwt:Issuer`, `Jwt:Audience`, `Identity:Consent:TermsVersion` | nom de l'API, nom du front, date des conditions |
| `Frontend:BaseUrl`, `Cors:AllowedOrigins` | l'adresse https du front |
| `ReverseProxy:KnownProxies` ou `KnownNetworks` | les adresses du proxy de l'hébergeur ; vides, toutes les limites par adresse IP comptent le proxy |
| `AllowedHosts` | le domaine de l'API (`*` aujourd'hui) |
| `random_page_cost` de PostgreSQL | `1.1` sur un disque SSD (4 par défaut) : la recherche d'un métier très fréquent dans notre base se sert alors de l'index. `ALTER SYSTEM SET random_page_cost = 1.1;` puis `SELECT pg_reload_conf();` |
| `VITE_API_BASE_URL` (front) | `/api/v1` |

**Base de données** : `dotnet ef migrations script --idempotent` (commande complète dans `CLAUDE.md`), à relire puis à passer avant de démarrer la nouvelle version.

**Une seule instance de l'API** pour commencer : les tâches IA et les tours du jour n'ont pas de verrou entre instances.

Faits par l'installation (`deploy/`) : HSTS et redirection https (Caddy), clés Data Protection gardées dans un volume (retour de Google). Reste, détail dans `docs/backlog.md`, « Reporté » : `/health` séparé en deux.

**Licence** : QuestPDF est en licence Community, à revoir selon le chiffre d'affaires.
