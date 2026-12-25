# UC-103 et UC-104 : alertes d'offres et rappels de date limite

**Statut** : terminé le 2026-12-25 (back et front, mode light). Source : PRD ALERT-01, TRACK-01 et écran E22. Le user a demandé de prendre les options recommandées jusqu'à la fin du MVP.

| UC | En tant que | Je veux |
|---|---|---|
| UC-103 | candidat | recevoir chaque jour les nouvelles offres proches de mon CV |
| UC-104 | candidat | être prévenu 2 jours avant la date limite d'une offre que je n'ai pas encore envoyée |

## Règles

### UC-103 : alertes

| # | Règle | Exemple |
|---|---|---|
| R1 | Une alerte dit un métier, une ville (vide : tout le pays), un contrat (vide : tous) et une proximité minimale. Une annonce qui ne nomme que d'autres contrats est écartée ; sans contrat écrit, elle passe. | « Comptable », Douala, CDI, proche |
| R2 | 3 alertes au plus par compte. Il faut un CV global. L'alerte est gratuite. | la 4e est refusée : `JOB_ALERT_LIMIT` |
| R3 | La même recherche sert à tous les comptes pendant 3 jours. Un compte déclenche une seule recherche payée par jour ; ses autres alertes passent les jours suivants. Une recherche en échec compte aussi. Une offre lue par un candidat ne sert aux autres que si la page **vraiment lue** (après redirection) est l'annonce d'un site d'emploi public connu, sans paramètre dans son adresse. | 100 comptables à Douala : une seule recherche payée |
| R4 | On ne montre que ce qui atteint la proximité voulue, jamais deux fois la même annonce. Assistant ou fournisseur en panne : rien aujourd'hui, jamais une proximité inventée. | |
| R5 | 10 annonces comparées par jour et par compte ; une offre s'efface après 30 jours. | |
| R6 | Arrêter une alerte efface aussi ses offres. | |

### UC-104 : rappels

| # | Règle | Exemple |
|---|---|---|
| R1 | Un rappel part 2 jours avant la date limite, seulement si la candidature n'est pas envoyée. | limite le 10 : rappel le 8 |
| R2 | Un seul message par jour, qui réunit offres et dates limites. Sur le téléphone si le candidat l'a accepté, sinon par e-mail si l'adresse est vérifiée, sinon rien : tout reste visible dans l'écran. | |
| R3 | La notification du téléphone ne dit ni l'offre ni l'entreprise : « Nouvelles offres ou date limite proche ». | |
| R4 | Le candidat coupe les rappels quand il veut ; ils sont actifs par défaut. | |
| R5 | Les messages partent de 7 h à 19 h, heure du Cameroun, aux comptes venus dans les 30 derniers jours. | |

Coût : 0 crédit. Dépense bornée par `JobAlerts:SearchesPerDay` (10 recherches Apify par jour pour toute la plateforme).

## Technique

- Modules `JobAlerts` (tables `job_alerts`, `job_alert_offers`, `alert_searches`) et `Notifications` (tables `daily_notices`, `push_subscriptions`, `deadline_reminder_optouts`), migration `JobAlertsAndNotices`.
- `DailyNoticeService` fait un tour toutes les 15 minutes entre `SendFromUtcHour` et `SendUntilUtcHour` ; l'avis du jour est enregistré **avant** l'envoi, un compte n'est donc jamais prévenu deux fois.
- Notification sans contenu (VAPID seul, sans chiffrement) : le service worker affiche un texte fixe. L'adresse d'envoi est limitée aux services de Google, Mozilla, Apple et Microsoft (SSRF). Clés : `npx web-push generate-vapid-keys`, section `Push` ; vides, les notifications sont coupées et `pushPublicKey` vaut `null`.

| Route | Réponse |
|---|---|
| `GET /me/job-alerts` | `{ alerts[], offers[], maxAlerts }` |
| `PUT /me/job-alerts/{id}` | 200 ; 404 `GLOBAL_CV_NOT_FOUND` ; 422 `JOB_ALERT_LIMIT`, `JOB_ALERT_INVALID` ou recherche invalide |
| `DELETE /me/job-alerts/{id}` | 204 ; 404 `JOB_ALERT_NOT_FOUND` |
| `POST /me/job-alerts/offers/{id}/offer` | 202, l'offre importée (comme UC-096) |
| `GET /me/notifications` | `{ pushPublicKey, hasPush, emailVerified, remindsDeadlines, deadlines[] }` |
| `PUT /me/notifications` | 204 |
| `PUT`, `DELETE /me/push-subscriptions/{id}` | 204 |

### Limites connues

- Audit de sécurité du 2026-12-25 : 4 constats importants corrigés (adresse avec jeton partagée, redirection, échecs non comptés, budget pris par un seul compte). Restent acceptés : une annonce piégée peut se faire classer « très proche » (le candidat lit l'annonce avant d'envoyer) ; avec plusieurs instances de l'API, le tour du jour ferait deux fois les mêmes appels (message jamais doublé) : verrou à poser avant de passer à deux instances.
- Les recherches d'alertes s'ajoutent au budget mensuel d'UC-096 : `JobAlerts:SearchesPerDay` × 30 au plus. Le plafond de dépense du compte Apify doit couvrir les deux.
- Au-delà du budget du jour, une alerte reçoit la dernière recherche connue, ou rien.
- Un envoi raté (service de notification en panne) n'est pas rejoué : le message du lendemain le remplace.

## Front (E22)

- Route `/app/alerts`, module `modules/candidate/alerts` ; formulaire en feuille ou en page `/app/alerts/new` et `/app/alerts/:alertId`. Entrées : une ligne dans le profil, une carte sous la recherche d'offres et dans la liste des offres (« Recevoir ces offres chaque jour », préremplie avec la recherche en cours).
- **En haut, « À envoyer bientôt »** : les offres dont la date limite approche (`deadlines`), avec « Avant le 8 janvier », vers l'offre. Rien à afficher : le bloc est absent.
- **« Nouvelles offres »** : poste, entreprise, ville, site, date, proximité en mots (« Très proche de votre CV », « Proche »), jamais un pourcentage. Une offre déjà ouverte est plus discrète. Action par offre : « Adapter mon CV », qui l'importe (202) et ouvre l'écran de l'offre, comme `useOpenFoundOffer`.
- **« Mes alertes »** (3 au plus) : le métier, la ville, le contrat ; modifier, arrêter (confirmation : ses offres s'effacent aussi).
- **Formulaire** : métier (choix du CV et du métier, **avec un champ libre dessous**), ville (vide : tout le pays), contrat, proximité (« Proches et très proches » par défaut). Gratuit, écrit sur le bouton. L'id de l'alerte vient du front.
- **Après la création** : dire que les premières offres arrivent demain matin, puis proposer de se faire prévenir.
- **« Me prévenir »** : bouton qui demande la permission **au clic**, jamais à l'ouverture. Absent si `pushPublicKey` est `null` ou si le navigateur ne sait pas ; sur iPhone hors application installée, dire « Ajoutez l'application à l'écran d'accueil ». Permission refusée : dire où la rendre. Sans notification et sans e-mail vérifié : inviter à ajouter un e-mail (lien du profil).
- L'id de l'abonnement est généré par le front et gardé en `localStorage` ; à la déconnexion, on retire l'abonnement sans jamais bloquer la sortie.
- **Service worker** : `public/push-sw.js`, chargé par `workbox.importScripts`. Sur `push`, affiche le texte fixe dans la langue gardée par le navigateur (FR ou EN) ; sur le clic, ouvre `/app/alerts` ou remet au premier plan la fenêtre déjà ouverte.
- Interrupteur « Me rappeler 2 jours avant une date limite » (`remindsDeadlines`), avec affichage immédiat.
- États : vide sans alerte (illustration dessinée pour lui, action « Créer une alerte »), vide avec alerte (« Rien de nouveau pour l'instant »), sans CV global (vers la création du CV).
