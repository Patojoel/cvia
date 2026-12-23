# Backlog

Un seul cas d'usage « En cours » à la fois (skill `backend-workflow`). L'ordre suit le planning du PRD (§12) : socle, puis cœur IA, puis bêta Cameroun.

## En cours

Aucun. Le cœur IA (phase 2) est écrit, back et front. Le suivant est à choisir avec le user : bêta Cameroun (Referral, Admin) ou ajouts MVP du 2026-12-22.

- À confirmer par le user : l'exception `job_offer_link_readings` sans `user_id` (`docs/domains.md`).

## Terminé

UC-062 à UC-067 Lettre, CV sans CV global, modifier, versions, remonter, mettre à jour, terminés le 2026-12-23 en mode light (`docs/use-cases/UC-062-067-lettre-modifier-versions.md`).

- Backend : tables `cover_letters`, `tailored_cv_versions`, `cover_letter_versions` (migration `CoverLettersAndVersions`, avec reprise des contenus existants en version « générée ») ; tâches `cv.compose_tailor` et `cv.cover_letter` ; lettre 2 crédits, CV avec lettre 4, CV sans CV global 4 ; anti-invention de la lettre (chiffres et noms propres) ; 20 versions gardées ; mise à jour des CV adaptés sans IA.
- Le runner rejoue une seule fois, à la fin du même tour, une tâche qui attend une autre tâche (lettre lancée avant son CV).
- Audit `backend-security` : 0 critique ; 2 importants et 2 mineurs corrigés (CV global gratuit en supprimant pendant la génération, invention dans la lettre, lettre périmée, limites de débit). Suite complète : 997 tests au vert.
- Front : lettre (tons, rédaction suivie, retouche, copier, WhatsApp, PDF, Word, versions), case « Avec la lettre » sur l'offre, parcours guidé depuis une offre, éditeur du CV adapté, versions, feuilles UC-066 et UC-067 ; `npm run check` au vert (225 tests). Écrans non vérifiés dans un navigateur.
- Reste noté : clés étrangères composites (`user_id`, id) en durcissement ; l'échec du CV dans le lot CV et lettre (4 crédits rendus) est vérifié par lecture du code, pas par un E2E.

UC-050 à UC-061 Offres et CV adaptés, terminés le 2026-12-23 en mode light (`docs/use-cases/UC-050-061-offres-cv-adaptes.md`) : texte, capture, lien (garde SSRF), correction de fiche, score, CV adapté à 3 crédits, renommer, dupliquer, supprimer, PDF et Word. Écarts MVP notés dans la fiche.

UC-048 Personnaliser l'apparence du CV, terminé le 2026-12-22 en mode light, sans agents (`docs/use-cases/UC-047-048-ameliorer-ia-personnaliser.md`).

- Ce qui se règle : couleurs (palette ou code libre, contraste WCAG vérifié), 4 polices embarquées dans le PDF, taille, espacement, photo ronde ou carrée.
- Gratuit, et gardé quand on change de modèle.
- Migration `CvStyles`. m1 ouvert. Aperçus vérifiés en image ; aucune vérification de l'écran dans un navigateur.

UC-047 Améliorer son CV global avec l'IA, terminé le 2026-12-22 en mode light, sans agents (`docs/use-cases/UC-047-048-ameliorer-ia-personnaliser.md`).

- Coût : 1 crédit pour une section, 2 crédits pour tout le CV. Deux propositions par appel, la seconde offerte.
- Expériences et diplômes exclus.
- Le CV ne change qu'avec « Garder », puis « Enregistrer ».
- Migration `CvImprovements`. m1 ouvert. Aucune vérification visuelle dans un navigateur.

UC-037 Supprimer son CV global, avec l'éditeur avec aperçu en direct, l'écran Mise en page unique, la retouche vue sur le CV et la densité réduite, terminés le 2026-12-22 en mode light, sans agents (`docs/use-cases/UC-037-supprimer-cv-global.md`, maquettes des étapes 3 et 4 validées par le user). `DELETE /me/cv`, événement `cv.global_cv_deleted` consommé par `Documents`. Enregistrement par bouton à la place de l'enregistrement automatique. Aucune migration. m1 ouvert (copie locale après déconnexion). Aucune vérification visuelle dans un navigateur.

UC-040 à UC-046 Photo, modèles, formats, PDF, Word et retouche, terminés le 2026-12-22 en mode light, sans agents (`docs/use-cases/UC-040-046-documents.md`, maquettes validées par le user). Photo recadrée et réduite sur le téléphone (600 × 600 JPEG), 4 modèles par pays (classique, moderne, compact, élégant) avec aperçu réel de la première page, 5 formats (Afrique francophone et anglophone, France, Canada, États-Unis) qui décident de ce qui s'affiche, PDF QuestPDF (texte sélectionnable, moins de 500 Ko) et Word Open XML sans photo, titres en français ou en anglais, partage par le téléphone. Champs facultatifs du CV (date de naissance, nationalité, situation familiale, référents, `schema_version` 2). Retouche professionnelle par tâche IA (3 crédits débités à la livraison, rendus en cas d'échec ou de photo remplacée), l'originale reste. Migration `CvPhotosAndLayouts`. Auto-audit : 0 critique, m1 à m4 ouverts (fiche). Limite : Gemini ne génère pas d'images sur l'offre gratuite (la retouche échoue et rembourse tant que la facturation n'est pas activée). Aucune vérification visuelle dans un navigateur ; aperçus des 4 modèles vérifiés en image.

UC-031 à UC-036 CV global, terminés le 2026-12-21 en mode light (`docs/use-cases/UC-031-036-cv-global.md`, maquettes de l'étape 1 validées par le user). Parcours guidé (12 questions, brouillon enregistré, 3 crédits débités à la fin seulement), import d'un fichier ou d'une photo (PDF, Word, image ; 3 crédits), vérification de l'import, éditeur du CV global avec score sur 100 recalculé gratuitement, reformulation et saisie vocale. Tâches IA asynchrones (`ai_jobs`, réservation puis débit ou remboursement, une nouvelle tentative). Migration `GlobalCvAndAiJobs`. Assistant scénarisé seulement en Development et Test : sans fournisseur IA, les routes IA répondent 503 `AI_UNAVAILABLE`. Auto-audit sécurité : notes m1 à m5 ouvertes (fiche). Aucune vérification visuelle dans un navigateur.

Authentification UC-001 à UC-006, terminée le 2026-12-21 et branchée au front (branche `feature/auth-identity`). Partie métier validée le 2026-12-20 ; partie technique validée le 2026-12-21 (`docs/use-cases/UC-001-006-identity-conception-commune.md`). Construite en 5 lots :

| Lot | Contenu | Statut |
|---|---|---|
| 1 | Socle : outbox et relais, `processed_events`, erreurs 401/503, refus enregistrés, `23505` → `ConflictError`, CSRF, limiteurs ; pays + seed + `GET /countries` ; `IOtpSender` SMTP (Mailpit) | fait |
| 2 | UC-002 Demander un code | fait |
| 3 | UC-003 Se connecter par code (+ ouverture de session, cookies, `GET /me`) | fait |
| 4 | UC-005 Rester connecté + UC-006 Se déconnecter | fait (aucune migration) |
| 5 | UC-004 Se connecter avec Google (réel ou fake) | fait (aucune migration) |

UC-007a Changer la langue de l'interface depuis le profil, terminé le 2026-12-21 en mode light (`docs/use-cases/UC-007a-changer-langue-profil.md`). UC-007 découpé : la langue maintenant, le pays (UC-007b) avec ou après Billing. `PUT /me/ui-language` (204), aucune migration, aucun événement ; ni `query-perf` (aucune lecture), ni `backend-security` (hors périmètre critique, décision du user). Front : choix sur E20 appliqué tout de suite, envoi différé hors ligne (dernière valeur), langue du compte appliquée dans l'espace connecté, y compris au retour de Google (oubli de UC-004 R6 corrigé). Le PRD n'était pas dans le dépôt : hypothèses de la fiche acceptées par le user, à reconfirmer.

UC-008 Ajouter un e-mail + UC-009 Confirmer son e-mail par lien, terminés le 2026-12-21 en mode light (`docs/use-cases/UC-008-009-email.md`, règles `[DÉFAUT]` non validées par le user). `PUT /me/email` (limiteur `email-user`, 3 par heure et par compte), `POST /auth/email/confirm` (anonyme, en-tête CSRF, limiteur `auth-ip`), `GET /me` expose `emailVerified`. Migration `UserEmailConfirmations` (table `user_email_confirmations`, unicité de l'adresse limitée aux adresses vérifiées). Audit `backend-security` : 0 critique, 0 important ; m1 et m6 corrigés, m2 à m5 et m7 ouverts (section plus bas). Front : feuille « e-mail » sur E20, page `/email/confirm` (jeton retiré de l'URL, `no-referrer`). Au passage, `CvIaApiFactory.CreateToken` prend l'heure de la fausse horloge (`now:`) : les jetons créés avec l'heure réelle étaient refusés après 10 h UTC (bombe à retardement, cause de l'échec intermittent vu pendant UC-007a).

UC-012 Ajouter et vérifier un numéro sur un compte Google, terminé le 2026-12-21 en mode light, sans agents (`docs/use-cases/UC-012-ajouter-numero-compte-google.md`). `POST /me/phone-number/code` (code d'ajout lié au compte qui le demande, message dans la langue du compte) et `PUT /me/phone-number` (204 ; `PHONE_NUMBER_TAKEN` après le bon code, sans fusion). Un code d'ajout ne connecte personne et un code de connexion n'ajoute rien. Limites et blocage communs au numéro. `PhoneNumberVerified` annoncé, en attente de `Billing`. Migration `OneTimeCodeRequester` (une colonne nullable). Audit de sécurité par la session principale (décision du user) : 0 critique, 0 important, m1 à m3 notés dans la fiche. Front : feuille « numéro » sur le profil et rappel sur l'accueil (non refermable).

UC-020 Offrir les crédits de bienvenue + UC-021 Voir son solde, terminés le 2026-12-21 en mode light, sans agents (`docs/use-cases/UC-020-021-credits-bienvenue-solde.md`). Premier cas d'usage du module `Billing`. `PhoneNumberVerified` porte désormais le pays du compte ; le consommateur `billing.grant_welcome_bonus` offre **5 crédits** (réglage par pays, `billing_countries`), une fois par empreinte de numéro, avec une échéance à 90 jours. `GET /me/credits` : solde et 50 derniers mouvements. Migration `BillingCredits` (4 tables). Audit de sécurité par la session principale : 0 critique, 0 important ; m1 (une SIM = 5 crédits), m2 (rotation de la clé HMAC), m3 (pays du compte Google), m4 (immuabilité par le code) notés dans la fiche. Front : solde sur l'accueil (relu 3 s après une vérification récente), message « 5 crédits offerts pour commencer » une fois par navigateur, solde et historique sur l'onglet Crédits.

UC-023 Recharger par Mobile Money, terminé le 2026-12-21 en mode light, sans agents (`docs/use-cases/UC-023-recharger-mobile-money.md`). `GET /me/payment-methods`, `POST /me/payments` (`Idempotency-Key`, limiteur `payment-user`), `GET /me/payments/{id}` (statut déduit), webhook signé `POST /webhooks/payments/{provider}` (anonyme, sans CSRF). Relance de l'état par tâche de fond ; crédits par `billing.payment_confirmed` → `PurchaseCredits`. Simulateur en Development et Test seulement. Migration `Payments`. Audit de sécurité par la session principale : 0 critique ; **I1 à traiter avant l'agrégateur réel** (encaissement lancé avant l'enregistrement), m1 à m5 notés. Front : packs cliquables, écran de paiement E18, écran d'attente.

UC-022 Voir les packs de crédits de son pays, terminé le 2026-12-21 en mode light, sans agents (`docs/use-cases/UC-022-voir-packs-credits.md`). `GET /me/credit-packs` : packs du pays du compte (lu par `GetMeQuery` d'`Identity`), triés, avec la devise ; pays sans pack : liste vide, jamais 404. Migration `CreditPacks` (table `credit_packs`, colonne `billing_countries.currency`, seed CM : 10 = 1 000, 30 = 2 500 « Le plus choisi », 70 = 5 000 FCFA). Audit de sécurité par la session principale : 0 critique, 0 important ; m1, m2, m4 à reprendre dans UC-023, m3 (limiteur) avant la bêta. Front : section « Recharger » sur l'onglet Crédits, bouton de recharge toujours « Bientôt disponible ».

UC-023 I1 corrigé le 2026-12-21 : le paiement est enregistré (transaction 1), puis l'encaissement est demandé hors transaction, puis son lancement est enregistré (transaction 2, table `payment_launches`, migration `PaymentLaunches`). Un fournisseur indisponible termine le paiement en échec (`launch:unavailable`) et une nouvelle clé peut repartir.

UC-024 Expirer les crédits offerts + UC-025 Réserver, débiter et rendre, terminés le 2026-12-21 en mode light, sans agents (`docs/use-cases/UC-024-025-cycle-des-credits.md`). Offerts dépensés en premier ; tâche `WelcomeBonusExpiryService` ; UC-025 sans route, prêt pour le premier cas d'usage IA. Migration `CreditLifecycle`. Audit : 0 critique, 0 important. Front : rappel des crédits offerts et nouveaux genres dans l'historique.

UC-010 Supprimer son compte, UC-011 Effacer à 30 jours, UC-013 Lier Google, UC-007b Changer de pays, terminés le 2026-12-21 en mode light, sans agents (`docs/use-cases/UC-010-011-013-007b-cycle-du-compte.md`). Suppression bloquée sans retour (code SMS, ou Google pour un compte sans numéro), blocage du jeton à chaque requête, effacement par `AccountPurgeService`, lien Google depuis le profil, pays parmi les pays ouverts (30 jours, pas pendant un paiement en attente). Migration `AccountLifecycle`. Audit : 0 critique, 0 important, m1 à m4 dans la fiche. Front : profil complet (Google, pays, suppression).

## À faire

### Identity (phase 1, socle)

Dans l'ordre des dépendances. Les fiches UC-001 à UC-006 sont dans `docs/use-cases/`.

| N° | Cas d'usage | Exigences PRD | Écran | Fiche |
|---|---|---|---|---|
| UC-001 | Choisir la langue au premier lancement | AUTH-04 | E01 | terminé |
| UC-002 | Demander un code OTP (pays, numéro, canal) | AUTH-01, AUTH-04 | E02 | terminé |
| UC-003 | Se connecter avec le code OTP (crée le compte la première fois et annonce « numéro vérifié ») | AUTH-01, AUTH-03 | E03 | terminé |
| UC-004 | Se connecter avec Google (compte sans numéro possible) | AUTH-02 | E02 | terminé |
| UC-005 | Rester connecté (renouveler la session) | PRD §7, §10 | aucun | terminé |
| UC-006 | Se déconnecter | PRD §7 | E20 | terminé |
| UC-007a | Changer la langue de l'interface depuis le profil (découpage validé le 2026-12-21) | AUTH-04 | E20 | terminé |
| UC-007b | Changer le pays du compte depuis le profil (devise, packs, moyens de paiement, conventions de CV : à écrire avec ou après Billing, avant l'ouverture d'un 2e pays ; d'ici là, pays en lecture seule) | AUTH-04 | E20 | terminé |
| UC-008 | Ajouter un e-mail | AUTH-02 | E20 | terminé |
| UC-009 | Confirmer son e-mail par lien | AUTH-02 | aucun (page `/email/confirm`) | terminé |
| UC-010 | Demander la suppression de son compte (confirmation par OTP ; le SMS part dans la langue du compte : UC-007a R9 ; trancher si un compte en cours de suppression peut encore se connecter : UC-007a Q5) | AUTH-05 | E20 | terminé |
| UC-011 | Purger les comptes supprimés depuis 30 jours (tâche du système) | AUTH-05 | aucun | terminé |
| UC-012 | Ajouter et vérifier un numéro sur un compte Google | AUTH-01, AUTH-03 | E20, rappel E04 | terminé |
| UC-013 | Lier Google à un compte existant depuis le profil | AUTH-02 | E20 | terminé |

### Billing (phase 1, socle)

Découpé le 2026-12-21 par la session principale (sans agents). Dans l'ordre des dépendances.

| N° | Cas d'usage | Exigences PRD | Écran | Fiche |
|---|---|---|---|---|
| UC-020 | Offrir les crédits de bienvenue à la vérification d'un numéro (5 crédits, une fois par numéro) | AUTH-03 | aucun | terminé |
| UC-021 | Voir son solde et l'historique de ses crédits (avec UC-020) | PAY-01 | E04, E17 | terminé |
| UC-022 | Voir les packs de crédits de son pays | PAY-01 | E17 | terminé |
| UC-023 | Recharger par Mobile Money (paiement, webhook signé) ; numéro vérifié exigé ; reprendre UC-022 m1, m2, m4 (pack relu en base et du pays du compte, prix figé à la création du paiement) | PAY-01 | E17, E18 | terminé |
| UC-024 | Expirer les crédits offerts après 90 jours (tâche du système ; d'ici là, des crédits offerts échus comptent encore dans le solde : UC-020 T3) | AUTH-03 | aucun | terminé |
| UC-025 | Réserver, débiter et rembourser les crédits d'une tâche IA | PAY-03 | aucun | terminé |

### Autres modules

Les modules ci-dessous restent **à découper par `usecase-writer`**. Les identifiants viennent du PRD §4.

| Phase PRD | Module | Exigences |
|---|---|---|
| 1. Socle | Billing | découpé plus haut (UC-020 à UC-025) ; 5 crédits offerts (décision du user 2026-12-21) |
| 1. Socle | Cv (CV global) | **terminé** (UC-031 à UC-036, 2026-12-21). CVG-01 à CVG-06. Demande du user (2026-12-20) : un **parcours d'accueil après l'inscription** qui mène à la création du CV global (écrans E05 choix de la méthode, E06 question guidée avec barre de progression, E07 vérification d'import), plus d'autres aides de prise en main à préciser. Réutiliser les briques des écrans de connexion (carrousel, progression, barre du haut). |
| 2. Cœur IA | JobOffers | **terminé** (UC-050 à UC-054, 2026-12-23) |
| 2. Cœur IA | Cv (CV adaptés, lettres) | **terminé** (UC-060 à UC-063, 2026-12-23) |
| 2. Cœur IA | Cv (modification, versions) | **terminé** (UC-047, UC-064 à UC-067, 2026-12-23) |
| 2. Cœur IA | Documents (modèles, PDF) | **terminé** (UC-040 à UC-046, 2026-12-22), EXP-01 à EXP-03 ; Word, formats par pays et retouche en plus |
| 3. Bêta | Referral | PAY-04 ; vérifie le code parrain rattaché au compte à l'inscription (UC-003, UC-004) |
| 3. Bêta | Admin | pays, packs, moyens de paiement, prompts, coûts |
| MVP (ajout du 2026-12-22, PRD §3 et §4.8) | Documents | FMT-01 formats Europass et Canada (Canada déjà fait par UC-040 à UC-046) ; SHARE-01 envoi sur WhatsApp ; SHARE-02 lien public et QR code |
| MVP (ajout du 2026-12-22) | Cv | TRAD-01 traduction FR et EN (2 crédits) ; MSG-01 message de candidature (1 crédit) |
| MVP (ajout du 2026-12-22) | JobOffers | ALERT-01 alertes d'offres (offres déjà analysées et flux publics autorisés, notification push ou e-mail) ; TRACK-01 suivi des candidatures |
| MVP (ajout du 2026-12-22) | Portfolio (nouveau module) | PORT-01 portfolio en ligne avec modèles par métier ; PORT-02 description des projets par l'IA (1 crédit) |
| V2 | WhatsApp, Interview, Concours | bot WhatsApp, simulation d'entretien texte et vocal, préparation aux concours administratifs, titre et résumé LinkedIn |
| Plus tard | B2B, Recruteurs | espace écoles et ONG, espace recruteurs |

## Reporté (constats de l'audit sécurité UC-000)

À traiter au moment indiqué, pas avant.

| Quand | Quoi | Pourquoi |
|---|---|---|
| Avant le premier déploiement | `UseForwardedHeaders` (proxies connus de l'hébergeur), HSTS hors Development, `AllowedHosts` en Production, URL publiques depuis une option `PublicBaseUrl` (jamais `Request.Host`) | sans eux, le limiteur par IP voit l'IP du proxy, et un en-tête `Host` forgé empoisonne les liens envoyés |
| Avant le premier déploiement | Redis avec `requirepass` ou ACL, et TLS | Redis local sans mot de passe n'écoute que sur 127.0.0.1 |
| Avant le premier fournisseur SMS réel (audit I3) | Budget global d'envoi de SMS par pays et par jour (plafond de coût, alerte), en plus des limiteurs par IP, par numéro et par appareil | un attaquant qui change d'IP et de numéro peut faire payer des SMS (SMS pumping) |
| Cas d'usage Identity (audit M3) | Énumération d'une connexion en cours : en grande partie résolue par I2 (un autre appareil reçoit `OTP_EXPIRED` sans rien compter) ; à revoir si un second canal de vérification apparaît | |
| Avant le premier déploiement (audit M5) | HSTS et redirection HTTPS | les cookies `Secure` n'ont de sens que derrière HTTPS |
| Si le fournisseur SMS réel est lent (audit M7) | Envoi des SMS par l'outbox (le relais envoie, la requête n'attend plus) | aujourd'hui l'envoi est dans la transaction de la requête |
| Avant le premier déploiement | `/health` : séparer liveness (publique, sans base) et readiness (interne) | une requête en base par appel anonyme |
| Premier module avec un rôle admin (Admin) | Claim de rôle admin dans le jeton d'accès et politique d'autorisation | le limiteur, le refresh token, la révocation et les cookies sont faits (UC-002 à UC-006) |
| Avant le premier déploiement | Fournisseur SMS et WhatsApp réel derrière `IOtpSender` : l'API refuse de démarrer avec l'adaptateur SMTP (Mailpit) hors Development et Test | |
| Avant le premier déploiement | Data Protection persistée (clés partagées, chiffrées, `SetApplicationName`) : voir D5 | sans elle, un redémarrage invalide le cookie `cvia_google` en cours |
| Avant le premier déploiement | `Frontend:BaseUrl` et `Google:RedirectUri` en https, `ReverseProxy:KnownProxies`, `Identity:Secrets:HashingKey`, `Jwt:SigningKey` et chaîne de connexion dans le coffre | |
| User, en local | Mettre `VITE_API_BASE_URL=/api/v1` dans `frontend/.env` (il contient encore une adresse absolue). `frontend/.env.development`, non commité, le remplace en dev en attendant ; `.env.example` a déjà la bonne valeur | une autre origine que le front fait perdre les cookies de session |
| Avant la bêta | Textes définitifs des diapositives d'accueil et des conditions ; confirmer la grâce de 60 s du refresh token (Q à valider) | |

## Audit sécurité UC-005 et UC-006

Corrigés : **I1** (refresh et logout sortis de `auth-ip` : politique `session`, 10/min par jeton, filet 300/min par IP, 401 sans cookie avant toute commande) et **M1** (logout : cookies effacés quelle que soit l'issue, rejeu unique sur conflit de version).

Points ouverts :

| Réf. | Quoi |
|---|---|
| M2 | Consentement et parrain pris en query sur `google/start` : à traiter par l'acceptation des conditions au premier accès d'un compte Google, ou par un POST protégé contre le CSRF |
| M3 | `EmailIsTaken` à revoir dans AUTH-02 |
| D1 | `sid` dans le jeton d'accès et révocation côté Redis |
| D2 | Durée absolue de session de 180 jours |
| D3 | Terminer la session existante à la connexion |
| D4 | Client `google-keys` : timeout de 5 s et `RequestRefresh` |
| D5 | Data Protection persistée |

## Audit sécurité UC-008 et UC-009 (2026-12-21)

0 critique, 0 important. Corrigés : **m1** (caractères de contrôle et de direction refusés dans une adresse : un `\0` donnait un 500) et **m6** (page `/email/confirm` : jeton retiré de l'URL par `history.replaceState`, `referrer` désactivé, aucun script tiers).

Points ouverts :

| Réf. | Quand | Quoi |
|---|---|---|
| m2 | avec M7 (envois par l'outbox) | l'e-mail part avant la validation de la transaction : un conflit de version ou un rejeu de la stratégie Npgsql peut envoyer un lien mort ou un 2e lien (même schéma que l'OTP, sans fuite) |
| m3 | avant le premier déploiement | le limiteur `email-user` (3/h/compte) est en mémoire, par instance : ajouter un plafond par IP et par adresse destinataire (ex. 3 par jour) et un budget global d'envoi (réputation de l'expéditeur) |
| m4 | risque accepté (fiche A4, comme UC-004 R4) | `EMAIL_TAKEN` dit à un utilisateur connecté qu'une adresse est vérifiée sur un compte ; pour le fermer : 204 et un e-mail « adresse déjà utilisée » |
| m5 | avant la bêta | accaparement par hameçonnage : la victime qui clique un lien demandé par un autre compte y vérifie son adresse. Ajouter « ce n'est pas moi » dans l'e-mail (annule), le numéro masqué du compte demandeur, et une procédure de support |
| m7 | avec UC-010 et UC-011 | purger les liens échus et l'adresse en attente (peut-être celle d'un tiers) ; libérer l'e-mail à la suppression du compte (la cascade existe) |

## Terminés

- UC-000 : socle backend (2026-12-20). 78 tests verts, audit `backend-security` sans faille critique ; constats reportés ci-dessus.
