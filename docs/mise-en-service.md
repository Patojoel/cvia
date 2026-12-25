# Mise en service : ce qu'il reste à brancher

État au 2026-12-25, relevé dans le code. Les clés vivent dans `dotnet user-secrets` en local et dans le coffre de l'hébergeur ailleurs, jamais dans un fichier commité. Une clé `A:B` s'écrit `A__B` en variable d'environnement.

## Bloquant : sans eux, l'API ne démarre pas ou personne ne peut payer

| Service | État dans le code | À faire | Configuration |
|---|---|---|---|
| **SMS et WhatsApp** (codes de connexion) | un port `IOtpSender`, un seul adaptateur : l'e-mail de test (Mailpit). Hors `Development` et `Test`, l'API **refuse de démarrer** | choisir le fournisseur, écrire son adaptateur, ajouter un budget d'envoi par pays et par jour (fraude aux SMS) | `Identity:Otp:Sender` |
| **Mobile Money** (MTN, Orange) | un port `IPaymentProvider`, un seul adaptateur : le simulateur, interdit hors `Development` et `Test` | choisir l'agrégateur (le PRD cite Campay, Notch Pay, CinetPay), écrire son adaptateur et son webhook signé, puis changer la colonne `provider` de `payment_methods` par migration | `Billing:Payments` et les clés du fournisseur |
| **Carte bancaire** | **rien n'est écrit** : seuls MTN et Orange existent (`PaymentMethod`). PAY-01 la demande « selon le pays » | choisir un agrégateur qui la propose ; ajouter le moyen, la page de paiement du fournisseur et le retour vers l'application | |
| **Google** (connexion) | écrit et testé. Hors `Development` et `Test`, l'API **refuse de démarrer** sans identifiants | créer l'identifiant OAuth dans la console Google, avec l'adresse de retour en https | `Google:ClientId`, `Google:ClientSecret`, `Google:RedirectUri` |
| **Hébergement et domaine** | ni Dockerfile ni déploiement | héberger l'API et le front sous le même site (cookies), en https ; PostgreSQL 17 avec sauvegardes | voir « Réglages de production » |

## Nécessaire pour que tout marche

| Service | État dans le code | À faire | Configuration |
|---|---|---|---|
| **IA (Gemini)** | branché. Sans clé, les actions IA répondent « indisponible » | passer à une clé **payante** : avec l'offre gratuite, trois adaptations de CV en même temps dépassent le quota par minute (essai du 2026-12-25), et la retouche de photo est refusée ; ajouter les tarifs des modèles dans `ai_model_prices` par migration, sinon le tableau des coûts affiche « inconnu » | `Ai:Gemini:ApiKey`, `Ai:Gemini:Model`, `Ai:Gemini:ImageModel` |
| **E-mail (SMTP)** | écrit (confirmation d'adresse, alertes). Mailpit en local. TLS exigé hors développement | choisir le service, déclarer le domaine (SPF, DKIM, DMARC) | `Smtp:Host`, `Smtp:Port`, `Smtp:UseTls`, `Smtp:From`, `Smtp:Username`, `Smtp:Password` |
| **Notifications du téléphone** | écrit. Sans clés, l'e-mail prend le relais | créer les clés : `npx web-push generate-vapid-keys`, puis essayer sur un vrai téléphone | `Push:PublicKey`, `Push:PrivateKey`, `Push:Subject` |
| **Recherche d'offres (Apify)** | branché. Sans jeton, la recherche est cachée. Plafonds : 800 recherches sur 30 jours pour les candidats, 10 par jour pour les alertes, 0,02 $ par recherche | créer un compte dédié et un **nouveau jeton** (l'actuel est passé dans une conversation), fixer un plafond de dépense dans Apify, figer la version de l'outil ; avis juridique avant l'ouverture au public (annonces lues par Google) | `JobSearch:Apify:Token`, `JobSearch:Apify:MonthlySearches`, `JobAlerts:SearchesPerDay` |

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
| `VITE_API_BASE_URL` (front) | `/api/v1` |

**Base de données** : `dotnet ef migrations script --idempotent` (commande complète dans `CLAUDE.md`), à relire puis à passer avant de démarrer la nouvelle version.

**Une seule instance de l'API** pour commencer : les tâches IA et les tours du jour n'ont pas de verrou entre instances.

**À écrire avant le premier déploiement** (détail dans `docs/backlog.md`, « Reporté ») : HSTS et redirection https, clés Data Protection persistées (retour de Google), `/health` séparé en deux.

**Licence** : QuestPDF est en licence Community, à revoir selon le chiffre d'affaires.
