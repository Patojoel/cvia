# Glossaire : du métier au code

Un terme = un mot. Tout nouveau terme entre ici **avant** d'être codé. Le code est en anglais.

| Métier (FR) | Code | Remarque |
|---|---|---|
| CV global | `MasterCv` | exactement un par compte (R1) |
| CV adapté | `TailoredCv` | copie indépendante liée à une offre et à une version du CV global (R2) |
| Version d'un CV | `CvVersion` | historique, 20 dernières conservées (EDIT-03). Faux ami : la `Version` de concurrence |
| Offre d'emploi | `JobOffer` | source : lien, image ou texte |
| Fiche de l'offre | `JobOfferDetails` | données extraites (OFF-04) |
| Score de correspondance | `MatchScore` | 0 à 100, offre ↔ CV |
| Score de qualité | `QualityScore` | 0 à 100, CV global seul. Faux ami avec le précédent |
| Lettre de motivation | `CoverLetter` | ton : formel, administratif, moderne |
| Lien professionnel | `CvLink` | adresse https (LinkedIn, GitHub…) dans le CV global, 8 au plus ; `OnCv` = « Montrer sur mes CV » (UC-108). Faux ami : `PublicLink` |
| Site d'un lien | `CvLinkSites` | reconnu par l'adresse ; « Site web » = `website` |
| Lien demandé par l'offre | `AskedLinks` | sites que la fiche de l'offre demande (UC-108 R5, R6) |
| Modèle de mise en page | `Template` | faux ami : le modèle d'IA (`AiModel`) |
| Crédit | `Credit` | unité de paiement à l'usage |
| Pack de crédits | `CreditPack` (table `credit_packs`) | prix par pays, en devise locale (R11). Nom français et anglais saisi par l'admin (`credit_pack_names`), ordre `position`, un seul pack mis en avant par pays (« Le plus choisi ») |
| Prix en unité mineure | `PriceMinor` (`price_minor`) | prix en plus petite unité de la devise (ISO 4217) ; le franc CFA n'a pas de décimales : 2 500 FCFA = `2500`. Converti à l'affichage par `Intl` |
| Devise du pays | `Currency` (`billing_countries.currency`) | code ISO 4217 en majuscules (`XAF` pour le Cameroun), réglage de `Billing` par pays |
| Recharge | `TopUp` | achat d'un pack |
| Paiement | `Payment` | confirmé par le fournisseur uniquement |
| Réservation de crédits | `CreditReservation` | puis débit ou remboursement (R8) |
| Grand livre des crédits | `CreditEntry` (table `credit_entries`) | immuable : insertion seule, une correction est une nouvelle ligne ; montant signé, nature (`welcome_bonus`…), échéance facultative |
| Compte de crédits | `CreditAccount` | agrégat de `Billing`, clé `UserId` : le solde disponible (`credit_balances.available`, jamais négatif, écrit avec chaque mouvement) et les mouvements nouveaux |
| Solde | `Balance` | les crédits disponibles d'un compte ; 0 sans aucun mouvement (UC-021) |
| Parrainage | `Referral` | parrain `Referrer`, filleul `Referee` |
| Code parrain | `ReferralCode` | unique par compte (PAY-04). À l'inscription : retenu sur le téléphone (lien ou saisie facultative en E02), rattaché au compte sans vérification ; vérifié plus tard par `Referral` |
| Tâche IA | `AiJob` | génération en tâche de fond |
| Instruction de modification | `AiEditInstruction` | 1 crédit (EDIT-02) |
| Moyen de paiement | `PaymentMethod` | opérateur (MTN MoMo, Orange Money…) |
| Fournisseur de paiement | `PaymentProvider` | agrégateur (Campay, CinetPay…) |
| Pays | `Country` | ISO 3166, devise ISO 4217 |
| Code OTP | `OneTimeCode` | 6 chiffres, 5 min, à usage unique. Tables : `one_time_codes` (le code envoyé : empreintes, appareil, dates), `one_time_code_contexts` (pays, canal, langue, version des conditions ; `requested_by_user_id` : compte qui a demandé un code d'ajout de numéro, UC-012, `null` pour un code de connexion), `one_time_code_states` et `one_time_code_completed_steps` (les vérifications, UC-003). Le code en clair n'est jamais stocké |
| Compte | `User` | un par numéro de téléphone ou par compte Google (PRD §9 `Users`) ; un compte Google peut n'avoir aucun numéro, exigé avant tout paiement ou crédit offert (UC-012) |
| Numéro de téléphone | `PhoneNumber` | format international E.164 |
| Canal d'envoi du code | `OtpChannel` | SMS ou WhatsApp, actifs par pays |
| Blocage du numéro | `OtpLockout` | 15 min après 3 codes faux (AUTH-01) |
| Budget d'envoi des codes | `OtpSendBudget` | plafond de codes partis par pays sur 24 heures glissantes (UC-111 R4), réglage `Identity:Otp:DailyBudgetPerCountry` ; les demandes ordinaires s'arrêtent à 70 % |
| Téléphone confirmé | `OneTimeCodeHistory.IsConfirmed` | couple (numéro, appareil) qui a déjà saisi un bon code (UC-111) |
| Envoi incertain | | on ne sait pas si le message est parti : le code est gardé et compté (UC-111 R3) |
| Langue de l'interface | `UiLanguage` | FR ou EN ; faux ami : la langue d'un CV. Une fois connecté, c'est la langue du compte : elle vaut sur tout téléphone et pour les SMS et e-mails envoyés au compte ; elle se change depuis le profil (UC-007a) |
| Changer la langue de l'interface | `ChangeUiLanguage` | commande de UC-007a (`PUT /me/ui-language`, méthode `User.ChangeUiLanguage`) ; côté front, un choix fait sans réseau est un **changement de langue en attente** (la dernière valeur seulement), envoyé au retour du réseau |
| Langue d'un CV | `CvLanguage` | FR ou EN, propre à chaque CV ; indépendante de la langue de l'interface (PRD §6, UC-001 R7) |
| Profil | `Profile` (écran E20) | réglages du compte de l'utilisateur connecté : langue, pays, e-mail, déconnexion, suppression du compte |
| Session | `Session` | une par téléphone connecté ; ouverte, renouvelée, expirée, terminée ; 30 jours glissants |
| Jeton d'accès | `AccessToken` | courte durée |
| Jeton de renouvellement | `RefreshToken` | à usage unique, prolonge la session. Le précédent reste accepté 60 s (`SessionPolicy.PreviousTokenGrace`) ; rejoué plus tard, il fait **révoquer** la session (étape `revoked`, code `SESSION_REVOKED`) |
| Révocation | `revoked` | fin de session décidée par le système après le rejeu d'un jeton de renouvellement ; faux ami : la déconnexion (`logged_out`) est voulue par l'utilisateur |
| Connexion Google | `GoogleSignIn` | identifiant Google `GoogleId` (le `sub`). Flux « authorization code » côté serveur avec PKCE ; l'état tient dans le cookie `cvia_google` (Data Protection, 10 min). Tables `user_emails` (e-mail en minuscules, vérifié) et `user_google_identities` (UNIQUE `google_id`). Un compte Google est créé sans numéro et n'émet jamais `PhoneNumberVerified` |
| Fake Google | `FakeGoogleIdentityProvider` | en Development et Test sans `Google:ClientId` ni `Google:ClientSecret` : identité fixe `fake-google-demo` / `demo.google@cvia.local`, sans quitter l'application |
| Crédits de bienvenue | `WelcomeBonus` (ancien nom de la fiche : `SignupBonus`) | 5 crédits au Cameroun (réglage par pays, `billing_countries.welcome_bonus_credits`, décision du user 2026-12-21), à la vérification d'un numéro jamais crédité (pas pour un compte Google sans numéro), une fois par numéro pour toujours (`welcome_bonus_grants`), expirent après 90 jours (AUTH-03, R10). Écrits par `Billing` (UC-020), nature `welcome_bonus` dans le grand livre. En attente d'un numéro : `PendingWelcomeBonus`, un nombre à afficher (UC-021 R12) |
| Consentement | `Consent` | acceptation des conditions et de la politique de données (PRD §7), avant le code OTP ou Google ; date et version des textes. Version en vigueur : option `Identity:Consent:TermsVersion` ; gardée avec le code dans `one_time_code_contexts.terms_version` |
| Accès court | voir `AccessToken` | mot de l'utilisateur pour le jeton d'accès : 15 minutes |
| Compte créé (fait annoncé) | `UserRegistered` | à la création d'un compte, par OTP ou Google ; porte le pays, la langue et le code parrain éventuel |
| Numéro vérifié (fait annoncé) | `PhoneNumberVerified` | quand un numéro est prouvé par code OTP pour un compte ; déclenche les crédits offerts dans `Billing` |
| Appareil | `DeviceId` | téléphone ou navigateur qui demande un code ; limite de 10 codes par heure (UC-002). UUID v7 généré par le backend, gardé dans le cookie HttpOnly `cvia_device` (400 jours) ; colonne `device_id` de `one_time_codes` |
| Empreinte du numéro | `PhoneNumberFingerprint` | HMAC-SHA256 du numéro E.164 (32 octets, clé `Identity:Secrets:HashingKey`). Retrouve les codes d'un numéro sans le stocker ; sert aussi à `Billing` (« une fois par numéro »). Colonne `phone_fingerprint` |
| Compte | `User` | une personne qui a prouvé son numéro (ou, UC-004, son compte Google). Tables `users` (pays, langue, numéro), `user_registrations` (version des conditions, date d'acceptation, code de parrainage), `user_emails` (e-mail en attente ou vérifié ; UNIQUE seulement si vérifié), `user_email_confirmations` (lien de confirmation en attente : empreinte du jeton, UC-008), `user_google_identities` |
| Session | `Session` | la famille des jetons de renouvellement d'un appareil connecté. Tables `sessions`, `session_states` (étapes `opened`, `renewed`, `logged_out`, `revoked`), `session_completed_steps`, `session_refresh_tokens` (SHA-256 du jeton, jamais le jeton) |
| Jeton d'accès | `IAccessTokenIssuer` | JWT de 15 minutes dans le cookie `cvia_at` (`sub`, `iat`, `exp`, `iss`, `aud`, `typ=at+jwt`) |
| Jeton de renouvellement | `IRefreshTokenGenerator` | 32 octets aléatoires en base64url dans le cookie `cvia_rt` ; seul son SHA-256 est en base |
| Vérification d'un code | `CodeVerification` | une saisie du code : intention `verified` (`one_time_code_states`) et issue `confirmed` ou `rejected` (`one_time_code_completed_steps`) |
| Recharge, paiement | `Payment` | l'achat d'un pack par Mobile Money (UC-023) : prix et crédits figés à la création, statut déduit `pending` (10 min), `expired`, `confirmed` ou `failed`. Tables `payments`, `payment_states` (intention `paid`), `payment_collections` (fournisseur, moyen, référence, clé d'idempotence), `payment_completed_steps` (`confirmed` ou `rejected`) |
| Moyen de paiement | `PaymentMethod` | opérateur Mobile Money ouvert dans un pays : `mtn_momo`, `orange_money` (table `payment_methods`, avec le fournisseur qui l'encaisse) |
| Fournisseur de paiement | `IPaymentProvider` | l'agrégateur qui encaisse ; en Development et Test, le simulateur `simulator` |
| Numéro payeur | `PayerPhoneNumber` | le numéro qui valide le paiement ; prérempli avec celui du compte, modifiable, jamais stocké en clair (une empreinte est gardée environ une heure pour limiter les demandes, UC-023 R15) |
| Paiement confirmé (fait annoncé) | `PaymentConfirmed` | le fournisseur a encaissé le prix figé ; déclenche l'ajout des crédits achetés (nature `purchase`, sans échéance) |
| Crédits offerts | `CreditAccount.Offered` | la part offerte du solde (bienvenue), dépensée en premier ; ce qui reste d'un lot expire à 90 jours (UC-024, genre `expiry`) |
| Réservation de crédits | `CreditReservation` | crédits mis de côté au lancement d'une tâche IA, puis débités (`debit`) au succès ou rendus (`refund`) à l'échec ; une seule fin (UC-025) |
| Suppression du compte | `UserDeletion` | demande sans retour (UC-010) : le compte est bloqué tout de suite et effacé 30 jours plus tard par la tâche du système (UC-011, `PurgeDeletedAccount`). Table `user_deletions` |
| But d'un code | `OneTimeCodePurpose` | `sign_in`, `add_phone_number` ou `delete_account` : un code ne sert qu'au but pour lequel il a été envoyé |
| Changement de pays | `CountryChange` | UC-007b : un pays ouvert, au plus tous les 30 jours, pas pendant un paiement en attente. Table `user_country_changes` |
| CV global | `GlobalCv` | le CV complet du candidat, un par compte, source de tous les CV adaptés. Table `global_cvs`, contenu `CvDocument` en jsonb (`schema_version`) |
| Brouillon de CV | `CvDraft` | réponses du parcours guidé, enregistrées au fil de l'eau ; rien n'est payé tant que le CV n'est pas créé. Table `cv_drafts` |
| Premier CV | `firstCvFlow` (front), `CreateGlobalCv` | création gratuite et sans IA, une question par écran (UC-038) : Bienvenue (identité, demandée une seule fois), puis Travail, Études, Atouts, Langues, Modèle |
| Réponses proposées | `CvChoices` | métiers avec leurs tâches et atouts, villes, diplômes et langues d'un pays, à toucher au lieu d'écrire (UC-039). Tables `occupations` et `cv_choice_lists` |
| Choix selon le métier | `JobChoices` | tâches, compétences et diplômes d'un métier écrit par le candidat, proposés par l'IA puis gardés 90 jours pour tous (UC-093). Table `occupation_suggestions` |
| Import de CV | `CvImport` | CV lu dans un fichier ou une photo, à vérifier avant de devenir le CV global. Table `cv_imports` |
| Tâche IA | `AiJob` | travail long (import, composition) : crédits réservés au lancement, débités au succès, rendus à l'échec ; statut déduit de `ai_job_completed_steps` |
| Score du CV | `CvScore` | note sur 100 et conseils, recalculée à chaque modification, gratuite |
| Photo du CV | `CvPhoto` | photo carrée envoyée par le candidat (600 × 600), une par compte ; l'originale reste quand une retouche existe. Tables `cv_photos`, `cv_photo_retouches` |
| Retouche professionnelle | `photo.retouch` (tâche IA) | fond uni, lumière, netteté, tenue en option, sans changer le visage ; 3 crédits débités à la livraison |
| Modèle de mise en page | `CvTemplates` | le style du CV (classique, moderne, compact, élégant), proposé par pays (`document_country_templates`) |
| Format du CV | `CvFormats` | les usages d'une région (Afrique francophone, Afrique anglophone, France, Canada, États-Unis) : décide de la photo, des informations personnelles, des référents et du titre du résumé |
| Référent | `CvReferee` | personne qui peut recommander le candidat (« Referees »), affichée par le format Afrique anglophone |
| Administrateur, rôle admin | `Admin`, `AdminRole` (claim `cvia_admin`) | compte de l'équipe qui a le rôle admin (UC-070) ; c'est aussi un compte candidat normal. Table `user_admin_roles` ; le claim est posé par le serveur à chaque requête, jamais dans le jeton |
| Exploitant | `Operator` (`OperatorCommands`) | personne qui a accès au serveur ; seule à accorder ou retirer le rôle admin, par la commande `admin grant-role\|revoke-role` (UC-070, Q1). Faux ami : l'opérateur Mobile Money (`PaymentMethod`) |
| Espace admin | `admin` (espace front) | l'espace d'administration, nouvelle config `AppShell` (UC-072) |
| Journal d'administration | `AdminAuditEntry`, `IAdministrativeAction` | trace immuable de chaque action d'un admin : qui, quand, quoi, avant, après, motif (UC-073). Tables `admin_audit_entries`, `admin_audit_changes`. Faux ami : les logs techniques |
| Mise en vente d'un pack | `CreditPack.IsOnSale` (`is_on_sale`) | un pack hors vente n'est plus proposé mais reste lié à ses paiements (UC-079) ; un pack ne se supprime jamais |
| Réglages de recharge d'un pays | `BillingCountry` | crédits de bienvenue, devise, pack mis en avant, packs et moyens de paiement d'un pays, sous une seule version (UC-077 à UC-081) |
| Moyen de paiement ouvert | `PaymentMethodSetting.IsOpen` (`is_open`) | proposé aux candidats ; fermé, un paiement déjà lancé reste confirmable (UC-080) |
| Correction de solde | `CreditAdjustment` (nature `adjustment`, table `credit_adjustments`) | ajout ou retrait de crédits par un admin, avec un motif et un commentaire interne (UC-076) |
| Taux de change USD | `UsdExchangeRate` (`minor_per_usd`, table `usd_exchange_rates`) | unités mineures d'une devise pour 1 USD, réglé par l'admin (Q13) |
| Fiche de support | `SupportAccountView` | ce qu'un admin voit d'un compte, sans contenu ni numéro ; chaque ouverture est journalisée (UC-075) |
| Appel IA | `AiCall` (tables `ai_calls`, `ai_call_results`) | un appel au fournisseur IA, avec l'action (`AiActions`), le modèle, la version du prompt, les jetons, l'issue et le coût (UC-082) ; une tâche IA peut en compter plusieurs (nouvelle tentative) |
| Famille de consignes, version utilisée | `PromptFamily`, `PromptVersion`, `ActivePromptVersion` | les consignes d'un usage (`cv-assistant`, `job-offer-reader`, `photo-retouch`), leurs versions livrées dans le code et celle qu'un admin a choisie (UC-084) |
| Coût IA | `AiCost` (`cost_usd_micros`), tarif `AiModelPrice` (`ai_model_prices`) | coût d'un appel IA en micro-dollars, calculé avec le tarif du modèle ce jour-là ; « inconnu » si le fournisseur ne rend pas les jetons, jamais 0 (UC-082) |
| Version de prompt | `PromptVersion` | ex. `cv-assistant/v2`, `job-offer-reader/v1` ; une seule active par prompt (UC-084). Faux ami : la version d'un CV (`CvVersion`) |
| Indicateurs de la bêta | `BetaMetrics`, `BetaMetric` | indicateurs du PRD §13 (activation, conversion, réachat…), agrégés, par pays et par langue (UC-085) |
| Offre comparée au CV | `OfferComparison` | les demandes de l'offre, chacune trouvée dans le CV global ou à préciser, et les réponses du candidat (UC-068) |
| Demande de l'offre | `OfferDemand` | une activité, un outil ou un savoir-faire que l'offre demande ; « trouvée » seulement si une ligne du CV la prouve |
| Changement | `TailoringChange` | l'avant et l'après d'une partie du CV adapté, avec sa raison (UC-069) |
| Candidature | `JobApplication` | une par compte et par offre ; « à envoyer » n'est pas une candidature, c'est un CV adapté prêt sans envoi (UC-091) |
| Envoi | `ApplicationSend` | un message que le candidat a envoyé lui-même par e-mail ou WhatsApp, et qu'il a noté « C'est envoyé » ; la relance est un second envoi (UC-092) |
| Étape d'une candidature | `ApplicationStep` | réponse notée par le candidat : en attente, entretien, refusée, acceptée |
| Contact de l'offre | `JobOfferContact` | e-mail, téléphone ou adresse web, seulement s'il est écrit dans l'annonce |
| Grille d'une offre | `OfferGrid` | les demandes de l'offre avec leur poids, lues une fois par l'IA ; sert à noter tous les CV face à cette offre (UC-094) |
| Score à venir | `CvScoreStatus` | l'IA est en panne ou travaille encore : l'écran ne montre jamais un faux nombre (UC-094 R9) |
| Recherche d'offres | `JobSearch` | un métier cherché dans un pays, une ville et une période, ou à distance partout dans le monde : 5 crédits pour 10 offres, 10 pour 20 ; ce qui n'est pas trouvé est rendu (UC-096, UC-112) |
| Budget du fournisseur | `ProviderBudget`, `ProviderAllowance` | la dernière lecture de ce qu'il reste chez le fournisseur de recherche, en millionièmes de dollar ; notre plafond du mois et le pire coût d'une recherche (UC-121 R10) |
| Mes offres | `MyOfferReadModel`, `OfferSteps` | le tableau de toutes les offres du compte, trouvées, reçues ou données. Étapes déduites : nouvelle, à envoyer, envoyée, réponse (UC-113) |
| Offre retirée | `HideOffer`, table `hidden_offers` | sortie du tableau par le candidat ; son CV et sa candidature restent (UC-113) |
| Moyen de paiement activé | `IPaymentProvider.IsActivated` | le fournisseur l'accepte sur notre compte dans ce pays ; sans cela, l'admin ne peut pas l'ouvrir (UC-115) |
| Obtenir des offres | `ObtainOffers` | dans un pays prêt, des annonces de notre base données et débitées tout de suite, 1 crédit pour 2 arrondi au-dessus (UC-121) |
| Chercher ailleurs | `RequestElsewhereSearch`, `JobSearchPurposes.Complete` | compléter chez le fournisseur les offres prises dans notre base, au prix du total (UC-121 R8). `JobSearchPurposes.Elsewhere` : une recherche partie directement chez le fournisseur |
| Tri d'une recherche | `offers.rank`, `JobSearchTask` | la comparaison au CV, gratuite, faite après les offres ; elle se redemande si elle échoue (UC-121 R6) |
| Offre trouvée | `JobSearchResult`, `FoundOffer` | annonce de notre base ou du fournisseur, classée par proximité en mots, pas encore une offre du candidat ; `OpenFoundOffer` l'importe |
| Traduction d'un CV | `RequestCvTranslation` | un nouveau CV dans l'autre langue, sans rien inventer ; l'original ne change pas (UC-097) |
| Message de candidature rédigé | `WrittenMessage` | texte écrit par l'IA pour un e-mail ou WhatsApp, 1 crédit (UC-098). Faux ami : le message proposé d'office, gratuit et sans IA (UC-090) |
| Lien public | `PublicLink` | adresse secrète de la page d'un CV, fermée quand le candidat le veut (UC-100). Table `public_links` |
| Portfolio | `Portfolio`, `PortfolioProject` | présentation, 12 projets au plus et leurs images, un par compte (UC-101) |
| Modèle et couleur de site | `PortfolioTemplates`, `PortfolioPalettes` | l'allure du site (UC-118), chaque modèle a son écriture ; couleur et rubriques cachées sont le `PortfolioStyle` |
| Réalisation | `PortfolioProject` | le mot montré au candidat pour un projet du portfolio |
| Rubrique cachée | `PortfolioSections`, `HiddenSections` | à propos, parcours, compétences, liens : cachée, elle n'est pas envoyée au visiteur |
| Phrase d'accueil | `Headline` | 100 caractères ; vide : le métier du CV |
| Site | `PortfolioSite` | le portfolio en ligne à `/portfolio/<adresse>` (UC-110). Table `portfolio_sites` |
| Adresse du site | `SiteAddress` | 3 à 40 caractères, à un seul compte, gardée après retrait |
| Mettre en ligne, retirer | `PublishSite`, `UnpublishSite` | `published_at` rempli ou vide |
| Code de parrainage | `ReferralCode` | 8 caractères, un par compte, partagé par un lien `?ref=` (UC-105) |
| Parrain, filleul | `ReferrerId`, `UserId` de `Referral` | le parrain partage son code, le filleul s'inscrit avec ; chacun reçoit 5 crédits à la première recharge du filleul (UC-106) |
| Alerte d'offres | `JobAlert` | métier, ville, contrat et proximité voulue ; les annonces de la nuit dans notre base sont comparées au CV chaque jour (UC-103, UC-121 A1) |
| Les autres offres | `AlertOthers` | les annonces de la nuit d'une alerte au-delà des 3 gratuites du jour, avec leur prix ; calculées à la lecture, jamais gardées (UC-121 A3) |
| Message du jour | `DailyNotice` | un seul par jour et par compte, sur le téléphone ou par e-mail, offres et dates limites réunies (UC-104) |
| Mes données | `ExportMyData` | archive ZIP de tout ce qui appartient au compte (UC-107) |
| Source (d'offres) | `JobSource` | un site d'emploi que notre serveur lit (UC-119). Rien à voir avec la source d'une offre donnée par le candidat (lien, image, texte) |
| Essai (d'une source) | `JobSourceTrial` | la liste et 5 annonces au plus, lues sans rien garder dans la base d'annonces (UC-119 R10) |
| Passage de nuit | `NightPass` | la lecture des sources actives entre `StartHour` et `EndHour` (UC-120) : les listes, puis les pages nouvelles ou modifiées |
| Lecture (d'une source, une nuit) | `SourceReading` | une par source et par nuit : faite, en échec, refusée ou coupée, avec ses comptes |
| Annonce de notre base | `CatalogPosting` | un poste lu sur une source, avec son empreinte et son dernier jour d'ouverture ; à distinguer de l'offre d'un candidat (`JobOffer`) |
| Annonce lue | `PostingDraft`, `CatalogReading` | ce que la page ou l'assistant dit (`PostingDraft`), puis ce qui est gardé après vérification dans le texte visible (`CatalogReading`) |
| Copie (d'une annonce) | `source_page_readings.reason = 'copy'` | une page qui porte une annonce lue ailleurs, ou dans l'autre langue ; elle la garde en vie, sans jamais la changer |
| Retirer une annonce | `RemoveCatalogPosting`, `removed_postings` | l'administrateur efface une annonce signalée ; ses empreintes l'empêchent de revenir (UC-119 R14) |
| Ménage | `NightUpkeep`, `CatalogSweep` | la fin de la nuit : traductions réunies, annonces fermées et vieilles lectures effacées, pays réévalués |
| Activer, arrêter | `Activate`, `Stop` | étapes `active` et `stopped` d'une source |
| Métier (de la liste) | `Trade`, `TradeName` | un des 635 métiers de la liste, et un de ses noms courants normalisé (UC-121 R2). Différent d'`occupations`, les métiers proposés à la saisie (UC-039) |
| Métier d'un titre | `TradeFinder` | de 0 à 3 codes, lus dans la tête du titre |
| Normalisation | `CatalogWords` | la seule : minuscules, sans accents ni apostrophes, « oe », pluriel simple, `C++` et `C#` gardés |
| Empreinte d'une annonce | `PostingFingerprint` | SHA-256 du poste, de l'employeur et de la ville ; sans employeur, du poste, de la ville et du texte (UC-120 R9) |
| Annonce obtenue | `obtained_postings`, `ObtainedPosting` | une empreinte qu'un compte a déjà : ni recomptée, ni repayée (UC-121 R12) |
| Marque de copie | `PostingCopyMarks`, préfixe `copy:` | reconnaît la même offre quand un des deux sites n'écrit pas la ville : pays, poste et employeur (UC-121 R12) |
| Recherche sans résultat | `empty_searches`, `EmptySearch` | un compte à zéro, gardé 60 jours ; son métier inconnu part à l'IA la nuit (UC-122 R5) |
| À traiter | `todo`, `JobCatalogTodo` | les lignes de la vue d'ensemble qui demandent un geste, la plus urgente d'abord (UC-122 R6) |
| Recherche restée sans résultat | `WithoutResult`, `SearchWithoutResult` | compte à zéro ou offres cherchées et non trouvées ; un métier ou une ville de moins de 3 comptes devient « Autres » (UC-122 R5) |
| Annonce ouverte (à chercher) | `OpenPosting`, `IOpenPostings` | une annonce encore visible que le compte n'a pas obtenue |
| Pays préparé | `PreparedCountry` | un pays dont on prépare les sources ; « prêt » au seuil (UC-119 R12) |
| Liste de sources | `SourceListRow`, `ISourceListFile` | le fichier Excel ou JSON des sites d'un pays, et une de ses lignes |
| Étape d'une source | `SourceSteps` | `to_check`, `active`, `stopped`, `broken`, `discarded` |
| Mode de lecture | `SourceModes` | `html`, `api`, `sitemap`, `rss`, `browser`, `manual` |
| Verdict robots.txt | `SourceRobots`, `RobotsCheck`, `RobotsRules` | `allowed`, `forbidden`, `unreachable`, pour une adresse de liste exacte (UC-119 R6) |
| Conditions d'utilisation | `SourceTerms`, `TermsVerdicts` | `silent`, `allowed`, `forbidden`, `link_required`, lues par une personne (UC-119 R6 à R9) |
| Ce qui manque, ce qui refuse | `SourceReadiness` | `Missing` empêche d'activer ; `Refusals` ne laisse qu'écarter |
| Accord écrit | `WrittenAgreement` | ce que le site a écrit, seul moyen de remettre à contrôler une source écartée (UC-119 R7) |
