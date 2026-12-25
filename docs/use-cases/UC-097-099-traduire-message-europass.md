# UC-097 à UC-099 : traduire un CV, faire écrire son message, format Europass

> Source : PRD TRAD-01, MSG-01 et FMT-01. Choix pris sans validation écran par écran (consigne du user du 2026-12-25 : enchaîner avec les options recommandées jusqu'à la fin du MVP).
> Statut : terminé le 2026-12-25 (back et front, mode light).

## UC-097 Traduire un CV (TRAD-01)

**En tant que** candidat, **je veux** mon CV dans l'autre langue **pour** répondre à une offre en anglais ou en français.

| # | Règle | Exemple |
|---|---|---|
| R1 | 2 crédits, réservés au départ et rendus si la traduction échoue. | solde 5 → 3 ; échec → 5 |
| R2 | L'original ne change pas : la traduction est un **nouveau CV**, modifiable et téléchargeable, rangé dans « Mes CV ». | « Comptable confirmé · Sotrac (EN) » |
| R3 | On traduit le CV global ou un CV adapté, vers la langue qu'il n'a pas. | CV français vers le français : `CV_ALREADY_IN_LANGUAGE` |
| R4 | Anti-invention (R5 du PRD) : noms, entreprises, dates et nombres sont ceux de l'original ; un texte infidèle est refusé, puis la tâche échoue. | « 40 factures » reste 40 |
| R5 | La traduction du CV global ne vise aucune offre : ni score, ni lettre, ni candidature. | `TAILORED_CV_WITHOUT_OFFER` |
| R6 | La traduction d'un CV adapté garde son offre. Le CV « à envoyer » reste celui qui est dans la langue de l'offre. | offre en français : le CV français |

**Technique.** `POST /me/cv-translations` `{ id, tailoredCvId?, language }` + `Idempotency-Key` → 202, suivi par `GET /me/tailored-cvs/{id}` (`isTranslation`, `offerId` nullable). Tâche `cv.translate`. Migration `TranslatedCvs` (`tailored_cvs.offer_id` nullable).

## UC-098 Faire écrire son message de candidature (MSG-01)

**En tant que** candidat, **je veux** un message écrit pour cette offre **pour** ne pas envoyer un texte tout fait.

| # | Règle | Exemple |
|---|---|---|
| R1 | 1 crédit par message, rendu en cas d'échec. Le message proposé d'office (UC-090) reste gratuit. | |
| R2 | Un nombre ou un nom absent du CV et de l'offre, un lien ou une adresse : message refusé, nouvelle tentative, puis remboursement. | « 8 ans d'expérience » inventés |
| R3 | E-mail : l'assistant écrit l'objet et le corps ; la formule de fin, le nom et le téléphone sont ajoutés par le code. WhatsApp : quelques phrases (700 caractères), sans objet. | |
| R4 | Le ton est l'un de ceux de la lettre : formel, administratif, moderne. La langue est celle de l'offre. | |
| R5 | Une nouvelle demande est un nouveau message ; le plus récent de chaque canal est proposé sur l'écran « Postuler », modifiable et copiable. | |

**Technique.** `POST /me/job-offers/{offerId}/written-messages` `{ id, tailoredCvId?, channel, tone }` + `Idempotency-Key` → 202 ; `GET /me/written-messages/{id}` (`writing`, `ready`, `failed`). Table `written_messages`, tâche `application.message`.

## UC-099 Format Europass (FMT-01)

**En tant que** candidat, **je veux** un CV à l'ordre européen **pour** postuler en Europe. Gratuit.

- Ordre : informations personnelles, à propos de moi, expérience, formation, langues, compétences, le reste. Titres « À propos de moi » et « Compétences linguistiques ».
- Photo et date de naissance affichées seulement si elles sont données (la photo se masque). Situation familiale et références jamais affichées.
- Le format est un sixième choix de la mise en page ; ce n'est pas le logo ni le fichier officiel Europass.
- **Technique.** `CvFormats.Europass`, `CvSectionOrder` ; contrainte des tables `cv_layouts` et `document_countries` dans la migration `WrittenMessagesAndEuropass`.

## Front

- **UC-097** : action « Traduire en anglais » (ou « en français ») sur le CV global et sur un CV adapté, avec « 2 crédits » sur le bouton ; attente par la mascotte ; arrivée sur la page du nouveau CV. Étiquette de langue dans « Mes CV ». Un CV sans offre n'affiche ni score, ni lettre, ni « Postuler », ni liste des changements.
- **UC-098** : sur « Postuler », sous le message : « Écrire un message sur mesure », choix du ton, « 1 crédit » sur le bouton, puis le texte remplace le message proposé ; « Copier le message » en un geste.
- **UC-099** : le format apparaît dans la mise en page ; l'aperçu à l'écran suit le même ordre et les mêmes titres que le PDF.
- **UC-096 (complément)** : traduire `JOB_SEARCH_MONTHLY_LIMIT` et `JOB_SEARCH_EMPTY_LIMIT` ; dire sur le formulaire que le métier et la ville sont envoyés à un service de recherche externe, sans le nom ni le CV.
