# Backlog

Un seul cas d'usage « En cours » à la fois (skill `backend-workflow`). L'ordre suit le planning du PRD (§12) : socle, puis cœur IA, puis bêta Cameroun.

## En cours

**Mise en ligne de makebestcv.com** (`docs/installation-serveur.md`), commencée le 2027-01-02 : serveur préparé, Docker avec tunnel Cloudflare, pipeline GitHub avec accord avant chaque mise en ligne, envoi des codes fermé en attendant Meta (UC-111 R9). Audit `backend-security` : 0 critique, trois importants corrigés. Le site ouvrira d'abord fermé au public. Reste noté : prendre les images par empreinte plutôt que par étiquette ; copie des sauvegardes hors du serveur à rendre automatique.

**UC-111 Codes par WhatsApp** (`docs/use-cases/UC-111-code-whatsapp.md`) est écrit et audité ; il attend un vrai essai chez Meta (modèle « authentification » approuvé, jeton permanent, vrai numéro). **Bloqué le 2026-12-27** : Meta refuse la création du modèle tant que, probablement, l'entreprise n'est pas vérifiée (`docs/mise-en-service.md`, « WhatsApp »). Sans WhatsApp, un compte Google n'a pas de numéro vérifié et ne peut pas payer (UC-023 R1).

**Recherche sur notre base d'annonces**, codée le 2027-01-01 en mode light (UC-119 à UC-122, les 12 pas, `docs/use-cases/UC-119-122-recherche-sur-notre-base.md`) : sources contrôlées par l'administrateur, lecture chaque nuit, recherche et alertes servies par notre base, Apify en complément, suivi des coûts et de la recette. Six contrôles de sécurité, corrigés : 0 critique. À traiter :

- **Mise en service** : installer l'API sur le serveur, préparer le Cameroun (`docs/mise-en-service.md`, « Ouvrir un premier pays »), puis regarder une semaine de vraies lectures. Rien n'a encore été lu sur un vrai site.
- À décider par le user : l'export des données contient l'annonce entière, avec l'adresse et le contact que l'écran ne montre pas.
- Le suivi d'un mois dépasse l'objectif de 0,5 s au-delà d'environ 25 000 recherches par mois : à reprendre si ce volume arrive.

Pages sur toutes les listes, terminées le 2027-01-01 en mode light (demande du user) : historique des crédits entier (`GET /me/credits/entries`), CV adaptés, filleuls, recherches récentes, offres d'alerte, dates limites ; dans l'administration : journal, sites d'un pays, pays, à traiter, annonces trouvées, rapport, fiche de compte, coûts IA. Audit `backend-security` : 0 critique, 0 important, trois mineurs corrigés.

Écrans Crédits et paiement refaits le 2026-12-31 (UC-022, UC-023, front seulement) : trois variantes dessinées, la recommandée codée, vrais logos MTN MoMo et Orange Money.

Retouches demandées le 2026-12-30, terminées en mode light (front seulement) : tableau « Mes offres » par pages, composants sur Base UI, « Réessayer » sur les actions ratées, CV collé à l'écran sur ordinateur, lien d'origine des offres retiré. Répertoire de sources : 198 pays dans `offersexcel/`. Décision du user (2026-12-30) : notre base d'abord, Apify gratuit en complément, sans abonnement (UC-119 à UC-122).

Refonte des candidatures, terminée le 2026-12-28 en mode light (UC-112 à UC-115, `docs/use-cases/UC-112-115-offres-partout-et-postuler.md`, maquettes choisies par le user) : chercher dans tous les pays et à distance, 10 offres pour 5 crédits, tableau « Mes offres », postuler en quatre étapes, recharge préparée dans quatre pays. Migrations `CvAssistantV9`, `MyOffers`, `PreparedCfaCountries`. À traiter :

- Avant l'ouverture au public : nouveau jeton chez Apify. Pas d'offre payante (décision du user, 2026-12-30) : le plafond de l'application doit rester sous les 5 $ gratuits par mois (UC-121 R10).
- Demander à Notch Pay d'activer ses opérateurs hors du Cameroun, puis un vrai petit paiement en XOF avant d'ouvrir un pays.
- À décider par le user : huit offres trouvées sur dix n'ont pas d'e-mail ; le parcours ouvre alors l'annonce. Proposer de nouveau « Postuler sur le site » avec le CV et la lettre prêts ?
- Les 5 crédits offerts paient exactement une recherche de 10 offres : rien ne reste pour adapter un CV. À décider par le user.
- Sans CV global, « Créer mon CV » du parcours pour postuler ne ramène pas à l'offre.
- Premier chargement mesuré le 2026-12-28 : 339 Ko compressés (code 281, textes 34, styles 24) pour un budget de 300. Le 2026-12-30 : code 284. Déjà 333 au commit précédent. À alléger avant la bêta.
- Audits `backend-security` (UC-112, UC-113, UC-115) : 0 critique ; tous les constats sont corrigés.

Recharge depuis l'accueil, terminé le 2026-12-28 en mode light (UC-022, UC-023) : « Recharger » à côté du solde, carte avec les logos des opérateurs du pays, mêmes logos sous les packs et sur l'écran de paiement. Rien ne s'affiche si la recharge est fermée dans le pays.

Crédits offerts expliqués à l'écran, terminé le 2026-12-28 en mode light (UC-021 R12 et R13, choix B du user : un compte Google reçoit ses 5 crédits après la vérification de son numéro). Reste : « 5 crédits offerts » est écrit en dur sur l'écran de connexion et sa troisième diapositive, avant de connaître le pays ; à lire en base si un pays ouvre avec un autre nombre.

Crédits offerts (audit `backend-security`, 2026-12-28 : 0 critique, 0 important) :

- **Avant d'ouvrir un deuxième pays**, à décider par le user : le nombre de crédits suit le pays du compte (UC-020 R3), pas celui du numéro. Un compte ouvert dans un pays plus généreux reçoit plus avec un numéro camerounais. Conseillé : accorder le plus petit des deux réglages.
- Mineur, corrigé le 2027-01-01 : quand la session expire, le cache du front se vide ; le compte suivant ne voit plus le solde du précédent.
- Mineur, corrigé le 2027-01-02 : un compte dont la suppression est demandée pendant son propre tri du matin ne reçoit plus de message. Accepté : si les services de notification de ses appareils ne répondent pas, il reste une fenêtre de 25 secondes au plus.
- Mineur, plus ancien, à faire : une tâche IA déjà en file s'exécute même si la suppression du compte est demandée avant son tour (`AiJobRunner`), et le CV part chez le fournisseur d'IA. À décider avec : le sort des crédits réservés. Ne pas seulement l'exclure de la lecture, elle resterait en file jusqu'à la purge.

Le reste du MVP est écrit (2026-12-25), sauf le paiement par carte. Services à brancher, clés et réglages : `docs/mise-en-service.md`.

Paiements Notch Pay (audit `backend-security`, 2026-12-26), à traiter **avant l'ouverture au public** :

- N7 : premiers vrais webhooks reçus le 2026-12-27 (bac à sable, poste local par ngrok) : signature acceptée, paiement confirmé et crédité par le webhook en 7 secondes. À refaire en `Staging` avec l'adresse définitive, puis avec un vrai paiement de petit montant.
- Audit du 2026-12-27 (sécurité et idempotence) : double débit simultané corrigé, crédits perdus repris par la relance ; détail dans la fiche UC-023. I6 fermé : 5 demandes par heure et par numéro payeur (R15). Reste mineur : après une correction **partielle** du support, la relance n'ajoute pas le reste d'un paiement confirmé dont l'événement s'est perdu.
- m5 : `ReverseProxy` vide derrière un proxy en Production fait compter toutes les limites par adresse IP sur le proxy (voir « Au premier déploiement » plus bas).

E-mails (Brevo) : premier vrai envoi accepté le 2026-12-27, avec une adresse d'expéditeur provisoire. Il reste à vérifier un nom de domaine (Brevo code, DKIM, DMARC) et à autoriser l'adresse IP du serveur avant la production. Mineur (audit du 2026-12-27) : `PUT /me/email` garde une connexion à la base pendant l'envoi, 10 s au plus ; à sortir de la transaction si la charge le demande.

Site du portfolio (audit `backend-security`, 2026-12-26), à traiter **avant l'ouverture au public** :

- I3 : garder une adresse libérée pour son ancien titulaire. À décider par le user (conseillé : 90 jours).
- I4 : interrupteur « Montrer mon e-mail », et limite plus basse par adresse IP sur les sites inconnus (recherche de noms au hasard). L'interrupteur est à décider par le user.
- Signaler un site et le fermer depuis l'administration (vaut aussi pour la page publique d'un CV, UC-100).
- Images servies par le stockage d'objets ou un CDN plutôt que par PostgreSQL.
- Mineur : le 404 d'une page UC-100 perd l'en-tête `X-Robots-Tag`.

Codes par WhatsApp (audit `backend-security`, 2026-12-26), à traiter **avant l'ouverture au public** :

- Contrôle anti-robot (Turnstile ou preuve de travail) pour un numéro et un appareil inconnus quand le budget d'envoi se remplit. Sans lui, un attaquant réparti peut encore bloquer les nouvelles inscriptions par code ; Google reste ouvert. À décider par le user.
- Alerte quand la part des codes confirmés chute sur une heure, puis webhook d'état de Meta : certaines erreurs n'arrivent que par lui.
- Prévenir le titulaire quand la suppression de son compte est demandée (e-mail vérifié, ou modèle WhatsApp sans code).

## Terminé

UC-116 Créer son portfolio pas à pas, UC-117 Mon portfolio sur une seule page et UC-118 Six modèles animés, terminés le 2026-12-30 en mode light (`docs/use-cases/UC-116-118-portfolio-parcours-et-modeles.md`, maquette validée par le user : `docs/maquettes/portfolio-2026-12-28/`). Migration `PortfolioModels`. Parcours complet essayé dans Chrome avec une API simulée et des données fictives (360 px et ordinateur, clair et sombre). Un vrai téléphone n'a pas été essayé. Audit `backend-security` : 0 critique, constats corrigés (envoi d'images en masse, limites manquantes).

UC-108 Liens professionnels, UC-109 Choisir l'allure de son site et UC-110 Mettre son site en ligne, terminés le 2026-12-26 en mode light (`docs/use-cases/UC-108-liens-professionnels.md`, `docs/use-cases/UC-109-110-site-portfolio.md`, maquettes validées par le user dans `docs/maquettes/portfolio/`). Migration `PortfolioSites`. Audit `backend-security` : 0 critique, constats corrigés ou notés plus haut. Parcours complet essayé dans Chrome avec une API isolée et des données fictives (390 px et ordinateur, clair, sombre, anglais).

UC-074 à UC-086 Administration, terminés le 2026-12-25 en mode light (`docs/use-cases/UC-070-086-admin.md`, écrans A01 à A10). Migrations `CreditAdjustments`, `AdminPacksAndMethods`, `CountrySettings`, `AiCallsAndPromptVersions`. Audits `backend-security` : 0 critique ; les constats importants sont corrigés. À traiter :

- Avant la production (D1) : séparer le rôle PostgreSQL des migrations de celui de l'API, et retirer à l'API `UPDATE`, `DELETE` et `TRUNCATE` sur `admin_audit_entries` et `admin_audit_changes`.
- Avant le lancement public (D3, Q2) : vérification renforcée pour ouvrir l'espace admin.
- Tarifs IA (T5) : reportés ; les appels restent « coût inconnu » jusqu'à leur ajout dans `ai_model_prices` par migration. Les nouvelles tentatives internes du SDK Gemini ne sont pas comptées.
- Inscrire au journal les recherches de compte, avec une limite par jour ; une même clé d'envoi rejouée avec un autre commentaire garde le premier sans le dire.
- M5 : les indicateurs lisent tous les paiements confirmés ; pas d'index commençant par `user_id` sur `payment_completed_steps`, `payment_launches` et `credit_reservation_completed_steps`. À revoir quand les paiements se compteront en dizaines de milliers.
- Indicateurs : une cohorte de moins de 60 jours sous-estime le réachat ; un compte effacé en sort.

UC-094 à UC-107, terminés le 2026-12-25 en mode light, options recommandées prises à la demande du user (une fiche par groupe dans `docs/use-cases/`) :

| N° | Cas d'usage | Exigence | Crédits |
|---|---|---|---|
| UC-094, UC-095 | Score juste face à une offre et pour le CV global, sur des preuves | OFF-05, CVA-03, CVG-05 | 0 |
| UC-096 | Trouver des offres (Apify) | demande du user, prépare ALERT-01 | 2, rendus si rien n'est trouvé |
| UC-097 | Traduire un CV | TRAD-01 | 2 |
| UC-098 | Message de candidature | MSG-01 | 1 |
| UC-099 | Format Europass | FMT-01 | 0 |
| UC-100 | Page publique et QR code | SHARE-02 | 0 |
| UC-101, UC-102 | Portfolio, description d'un projet | PORT-01, PORT-02 | 0 et 1 |
| UC-103, UC-104 | Alertes d'offres, rappels | ALERT-01, TRACK-01 | 0 |
| UC-105, UC-106 | Parrainage | PAY-04 | 5 offerts à chacun |
| UC-107 | Télécharger ses données | §8 | 0 |

Migrations `CvScores`, `JobSearches`, `TranslatedCvs`, `WrittenMessagesAndEuropass`, `PublicLinksAndPortfolios`, `PortfolioImageSize`, `Referrals`, `JobAlertsAndNotices`. Audits `backend-security` : 0 critique restant. Tests au vert : 860 unitaires, 881 intégration (6 essais sur les vrais services lancés à part), 7 architecture, 477 front. Écrans vus dans Chrome avec une API isolée et des données fictives (360 px clair, sombre et anglais, ordinateur). Ni notification réelle, ni e-mail réel, ni paiement réel n'ont été essayés. À traiter :

- UC-096, vu le 2026-12-28 : l'outil de recherche Apify indique que son option `fetchDetails`, que nous envoyons, n'a plus d'effet ; `includeJobDetails`, facturée en plus, la remplace. Les textes d'offres peuvent donc être plus courts. À mesurer et à décider avec la refonte.
- Avant le lancement public : avis juridique sur les annonces lues par Google (UC-096), et un moyen de signaler et de fermer une page publique abusive (UC-100).
- Avant une deuxième instance de l'API : verrou des tâches IA (`SKIP LOCKED`) et des recherches Apify, limites de débit partagées. Un résultat payant arrivé après un remboursement n'est déjà plus enregistré (corrigé le 2026-12-25).
- Au premier déploiement : refuser de démarrer en production si `ReverseProxy` est vide.
- Plafond par compte : 200 CV adaptés, copies comprises (`TAILORED_CV_COPIES_LIMIT`, UC-061).
- Une SIM réinscrite après l'effacement de son compte peut être parrainée de nouveau ; deux alertes identiques sont permises.
- Essais sur le vrai modèle refaits le 2026-12-25 (`gemini-3.5-flash-lite`, données fictives), tous bons : choix par métier, scores, trois adaptations en 5 à 7 s. Le quota gratuit par minute ne supporte pas trois adaptations en même temps : clé payante avant les premiers testeurs. Un cas à la fois : `EVAL_CASE=0`.
- Front : premier chargement de 292 Ko compressés, CSS compris, pour 300 au plus : marge faible ; page HTML à part pour la page publique ; code admin à sortir du cache de la PWA.

Refonte de l'espace candidat en style « grille » (maquettes validées le 2026-12-23), écrite le 2026-12-24, front seulement : coque (en-tête bleu, barre d'action à la place des onglets, barre latérale bleue), accueil, Mes CV, CV global, offres, CV adapté, lettre, crédits, paiement, profil, photo et mise en page. `npm run check` au vert (236 tests). Écrans vus dans Chrome avec des données fictives (360 px clair et sombre, anglais, ordinateur), pas avec la vraie API.

- À confirmer par le user : l'exception `job_offer_link_readings` sans `user_id` (`docs/domains.md`).

UC-093 Des choix qui suivent le métier, écrit le 2026-12-24 en mode light (`docs/use-cases/UC-093-choix-selon-le-metier.md`). Avec lui, à la demande du user : le premier CV hors du layout du tableau de bord (`components/focus-shell`), la mascotte « le polo » sur tous les chargements (`components/mascot`, `components/feedback/Loaders`), et un champ libre au libellé explicite sous chaque liste de choix. Audit `backend-security` : 0 critique, 0 élevé ; 4 moyens corrigés. Tests au vert : 568 unitaires, 651 intégration (2 essais sur le vrai modèle ignorés), 7 architecture, 290 front. Écrans vus dans Chrome avec une API isolée et des données fictives. À traiter :

- Plafond global par jour sur les appels IA gratuits, et mémoire des textes refusés (détail dans la fiche).

UC-068 et UC-069 Adapter vraiment son CV à une offre, écrits le 2026-12-24 en mode light (`docs/use-cases/UC-068-069-adapter-a-l-offre.md`, maquettes validées par le user). Audit `backend-security` : 1 critique, 1 élevé et 6 moyens corrigés. Suites complètes au vert (531 unitaires, 646 intégration, 7 architecture, 283 front). Écrans vus dans Chrome avec une API isolée et des données fictives (360 et 390 px, clair, sombre, anglais, ordinateur). À traiter :

- Modèle IA : `gemini-3.5-flash-lite` gardé (adaptation de 5 à 20 s). `gemini-3.5-flash` n'a pas pu être jugé jusqu'au bout : 18 à 95 s par appel, puis quota gratuit épuisé. À refaire avec une clé payante (`TailoringEvaluation`).

UC-090 à UC-092 Postuler, suivre et relancer, écrits le 2026-12-24 en mode light (`docs/use-cases/UC-090-092-candidatures.md`, maquettes validées par le user), changés le 2026-12-25 à sa demande : l'e-mail et WhatsApp s'ouvrent préremplis, le candidat envoie lui-même, « Leur site » est retiré. L'envoi par nos serveurs a été supprimé, et avec lui ses points ouverts (limite par employeur, noms de marques, remise réelle). À traiter :

- M1 : texte caché d'une page d'offre, et alerte quand l'adresse de contact n'est pas du domaine de l'employeur.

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

UC-038 et UC-039 Créer son premier CV étape par étape, terminés le 2026-12-24 en mode light (`docs/use-cases/UC-038-039-premier-cv.md`, variante A validée par le user : gratuit, remplace les 12 questions). `POST /me/cv`, `GET /me/cv/choices`, migration `CvChoices` (31 métiers du Cameroun en français et en anglais, à relire). Audit `backend-security` : 0 critique, 2 moyens et 3 mineurs corrigés. Suite complète : 1088 tests au vert ; front : 257 tests, build, et parcours vérifiés dans Chrome avec une API simulée (téléphone, ordinateur, sombre, anglais). Points ouverts :

- `PUT /me/cv` et `PUT /me/cv/draft` n'ont pas de limiteur propre (enregistrement à chaque étape : choisir un plafond large).
- Deux créations simultanées avec le même id : la perdante reçoit un 409 générique au lieu du CV créé (le bouton est désactivé pendant l'envoi).
- Routes que le front n'appelle plus : `POST /me/cv/draft/complete`, `POST /me/tailored-cvs/from-draft`, `POST /me/cv/imports/{id}/confirm`.
- Reformulation (UC-032) et saisie vocale (UC-033) : plus sur aucun écran, à remettre ou à retirer (user).
- Aucune page d'erreur dans le routeur (`errorElement`) : une page qui ne se charge pas affiche l'écran technique de React Router, en anglais.
- L'écran de connexion annonce 10 crédits offerts, le compte en reçoit 5 (user).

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

### Admin (phase 3, bêta)

Découpé le 2026-12-23 par `usecase-writer`. Dans l'ordre des dépendances. Fiche commune : `docs/use-cases/UC-070-086-admin.md`. Écrans A01 à A10 (le PRD n'en décrit aucun). Aucune action admin ne coûte de crédit.

| N° | Cas d'usage | Exigences PRD | Écran | Fiche |
|---|---|---|---|---|
| UC-070 | Accorder le rôle admin à un compte (exploitant, hors application, sans route publique) | §10 | aucun | terminé |
| UC-071 | Retirer le rôle admin (effet à la demande suivante) | §10 | aucun | terminé |
| UC-072 | Ouvrir l'espace d'administration (rôle vérifié à chaque demande) | §10 | A01 | terminé |
| UC-073 | Inscrire chaque action d'administration au journal (mécanisme) | §7, §9 | aucun | terminé |
| UC-074 | Retrouver un compte par son numéro ou son e-mail | §14 (support) | A02 | terminé |
| UC-075 | Voir la fiche de support d'un compte (crédits, paiements, tâches IA ; jamais le contenu des CV) | §14 | A03 | terminé |
| UC-076 | Corriger le solde d'un compte (nouvelle ligne au grand livre, motif obligatoire) | §9, §10 (remboursements manuels) | A03 | terminé |
| UC-077 | Créer un pack de crédits pour un pays (hors vente à la création) | §6, R11 | A04 | terminé |
| UC-078 | Modifier un pack (prix, crédits, ordre, mise en avant) | §6, §12 | A04 | terminé |
| UC-079 | Retirer un pack de la vente, ou l'y remettre | §9 | A04 | terminé |
| UC-080 | Ouvrir ou fermer un moyen de paiement dans un pays | §6 | A05 | terminé |
| UC-081 | Modifier les réglages d'un pays (crédits de bienvenue, langue par défaut) | §6 | A06 | terminé |
| UC-082 | Enregistrer le coût de chaque appel IA (mécanisme ; aujourd'hui seulement dans les logs) | §7, §8, §9 | aucun | terminé |
| UC-083 | Voir le tableau des coûts IA (par action, modèle, version de prompt, pays ; ratio coût / revenu) | §10, §12, §13 | A07 | terminé |
| UC-084 | Choisir la version active d'un prompt | §8, §10 | A08 | terminé |
| UC-085 | Voir les indicateurs de la bêta | §12, §13 | A09 | terminé |
| UC-086 | Consulter le journal des actions d'administration | `[HYPOTHÈSE]` | A10 | terminé |

Reporté après la bêta (raisons dans la fiche) : ajouter et ouvrir un pays, modèles par pays (avant la vague 2) ; ajout d'opérateur, choix du fournisseur et réconciliation quotidienne (avec l'agrégateur réel) ; écrire un prompt depuis l'admin ; rendre de l'argent ; suspendre un compte ; rôles admin séparés.

### Autres modules

Les identifiants viennent du PRD §4. Les modules sans « terminé » restent à découper par `usecase-writer`.

| Phase PRD | Module | Exigences |
|---|---|---|
| 1. Socle | Billing | découpé plus haut (UC-020 à UC-025) ; 5 crédits offerts (décision du user 2026-12-21) |
| 1. Socle | Cv (CV global) | **terminé** (UC-031 à UC-036, 2026-12-21). CVG-01 à CVG-06. Demande du user (2026-12-20) : un **parcours d'accueil après l'inscription** qui mène à la création du CV global (écrans E05 choix de la méthode, E06 question guidée avec barre de progression, E07 vérification d'import), plus d'autres aides de prise en main à préciser. Réutiliser les briques des écrans de connexion (carrousel, progression, barre du haut). |
| 2. Cœur IA | JobOffers | **terminé** (UC-050 à UC-054, 2026-12-23) |
| 2. Cœur IA | Cv (CV adaptés, lettres) | **terminé** (UC-060 à UC-063, 2026-12-23) |
| 2. Cœur IA | Cv (modification, versions) | **terminé** (UC-047, UC-064 à UC-067, 2026-12-23) |
| 2. Cœur IA | Documents (modèles, PDF) | **terminé** (UC-040 à UC-046, 2026-12-22), EXP-01 à EXP-03 ; Word, formats par pays et retouche en plus |
| 3. Bêta | Referral | **terminé** (UC-105 et UC-106, 2026-12-25). PAY-04 |
| 3. Bêta | Billing (agrégateur réel) | UC-023 : **Notch Pay écrit** (2026-12-26, essayé au bac à sable) ; clés réelles et webhook à déclarer (`docs/mise-en-service.md`) |
| 3. Bêta | Billing (carte bancaire) | PAY-01 « Mobile Money et carte selon le pays » : **à faire**, avec l'agrégateur réel |
| 3. Bêta | Admin | **terminé** (UC-070 à UC-086, 2026-12-25) : pays, packs, moyens de paiement, prompts, coûts |
| MVP (ajout du 2026-12-22, PRD §3 et §4.8) | Documents, Sharing | **terminé** (2026-12-25) : FMT-01 Europass (UC-099) et Canada (UC-040 à UC-046) ; SHARE-01 envoi sur WhatsApp, sans lien privé vers le CV (UC-090) ; SHARE-02 lien public et QR code (UC-100) |
| MVP (ajout du 2026-12-22) | Cv, JobApplications | **terminé** (2026-12-25) : TRAD-01 traduction FR et EN (UC-097) ; MSG-01 message de candidature (UC-098) |
| MVP (ajout du 2026-12-22) | JobAlerts, JobApplications | **terminé** : ALERT-01 alertes d'offres (UC-103, 2026-12-25) ; TRACK-01 suivi des candidatures (UC-090 à UC-092, 2026-12-24) et rappels (UC-104, 2026-12-25) |
| MVP (ajout du 2026-12-22) | Portfolios | **terminé** (UC-101 et UC-102, 2026-12-25) : PORT-01 portfolio en ligne avec modèles par métier ; PORT-02 description des projets par l'IA (1 crédit) |
| V2 | WhatsApp, Interview, Concours | bot WhatsApp, simulation d'entretien texte et vocal, préparation aux concours administratifs, titre et résumé LinkedIn |
| Après la V2 | JobOffers, application Android | OFF-06 (décision du user, 2026-12-23) : lire sur le téléphone du candidat les offres dont le site bloque notre serveur (ex. emploi.cm, 403 Cloudflare). Android seulement, avec Capacitor ; pas d'iPhone pour le moment. La page reste visible et le candidat répond lui-même à la vérification du site. Test du 2026-12-23 dans une fenêtre WebKit sur Mac : annonce lue (6 413 caractères) en 30 s environ. Prototype écrit dans `mobile/`, **jamais compilé ni testé sur un téléphone** : commencer par là. En attendant : « Ouvrir l'offre » puis « Coller l'annonce » (UC-052) |
| Plus tard | B2B, Recruteurs | espace écoles et ONG, espace recruteurs |

## Reporté (constats de l'audit sécurité UC-000)

À traiter au moment indiqué, pas avant.

| Quand | Quoi | Pourquoi |
|---|---|---|
| **Fait le 2026-12-31** (`deploy/`) | `UseForwardedHeaders` limité au réseau de Caddy, HSTS posé par Caddy, `AllowedHosts` réglé sur le domaine, URL publiques depuis `Frontend:BaseUrl` | sans eux, le limiteur par IP voit l'IP du proxy, et un en-tête `Host` forgé empoisonne les liens envoyés |
| Avant le premier déploiement | Redis avec `requirepass` ou ACL, et TLS | Redis local sans mot de passe n'écoute que sur 127.0.0.1 |
| Avant le premier fournisseur SMS réel (audit I3) | Budget global d'envoi de SMS par pays et par jour (plafond de coût, alerte), en plus des limiteurs par IP, par numéro et par appareil | un attaquant qui change d'IP et de numéro peut faire payer des SMS (SMS pumping) |
| Cas d'usage Identity (audit M3) | Énumération d'une connexion en cours : en grande partie résolue par I2 (un autre appareil reçoit `OTP_EXPIRED` sans rien compter) ; à revoir si un second canal de vérification apparaît | |
| **Fait le 2026-12-31** (audit M5) | HSTS et redirection HTTPS, par Caddy (`deploy/Caddyfile`) | les cookies `Secure` n'ont de sens que derrière HTTPS |
| Si le fournisseur SMS réel est lent (audit M7) | Envoi des SMS par l'outbox (le relais envoie, la requête n'attend plus) | aujourd'hui l'envoi est dans la transaction de la requête |
| **Réglé le 2026-12-31** | `/health` n'est pas publié : Caddy ne transmet que `/api/*` | une requête en base par appel anonyme |
| Premier module avec un rôle admin (Admin) | Claim de rôle admin dans le jeton d'accès et politique d'autorisation | le limiteur, le refresh token, la révocation et les cookies sont faits (UC-002 à UC-006) |
| Avant le premier déploiement | Fournisseur SMS et WhatsApp réel derrière `IOtpSender` : l'API refuse de démarrer avec l'adaptateur SMTP (Mailpit) hors Development et Test | |
| **Fait le 2026-12-31**, une seule machine | Data Protection persistée dans un volume (`deploy/compose.yml`). À chiffrer et à partager le jour où l'API tourne sur deux machines : voir D5 | sans elle, un redémarrage invalide le cookie `cvia_google` en cours |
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
