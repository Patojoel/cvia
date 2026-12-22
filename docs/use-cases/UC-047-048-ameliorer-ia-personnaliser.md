# UC-047 Améliorer son CV global avec l'IA, UC-048 Personnaliser l'apparence du CV

À valider par le user (partie métier et maquettes). Mode light, sans agents. PRD : EDIT-02, CVG-04, CVG-05, EXP-01, E08, E13, §5 (coûts), R5, R7, R8, R11.

## Partie 1 : métier

### UC-047 Améliorer son CV global avec l'IA

**En tant que** candidat, **je veux** que l'IA améliore une section de mon CV, ou tout mon CV d'un coup, **pour** avoir un texte plus professionnel sans le réécrire moi-même.

#### Où se trouve l'action

- **Après la création** du CV global (parcours guidé ou import) : sur l'écran du CV, une carte « Améliorer mon CV avec l'IA » avec le coût sur le bouton.
- **Dans l'éditeur**, sur chaque section améliorable : un bouton « Améliorer · 1 crédit ».
- **Dans les conseils du score** (gratuits, CVG-05) : quand un conseil vise une section améliorable, il porte le bouton « Améliorer · 1 crédit ».

#### Règles

| # | Règle | Exemple |
|---|---|---|
| R1 | Sections améliorables : titre du poste recherché, résumé, compétences (formulation et regroupement), projets, bénévolat, centres d'intérêt. | Awa améliore son résumé. |
| R2 | Sections exclues (décision du user) : **expériences** et **formations** (diplômes), ainsi que l'identité (nom, téléphone, e-mail, ville, date de naissance…), les langues et les référents. | Le bouton n'apparaît pas sur « Expériences ». |
| R3 | L'IA n'invente rien (R5 du PRD) : aucun nombre, diplôme, employeur, date, outil ou compétence qui n'est pas déjà dans le CV. Une sortie qui en ajoute est refusée, puis une nouvelle tentative, puis remboursement (R7). | « Gestion de 12 projets » n'apparaît pas si le CV ne parle pas de 12 projets. |
| R4 | Le candidat peut ajouter une consigne courte, facultative (200 caractères), ou choisir une suggestion rapide : « plus court », « plus formel », « plus percutant », « en anglais » (seulement si le CV est en anglais). | « Mets en avant le service client. » |
| R5 | Une amélioration est **proposée, jamais imposée** (CVG-04) : avant et après côte à côte, puis « Garder » ou « Laisser comme avant ». Rien ne change dans le CV sans « Garder ». | |
| R6 | Une section améliorée et gardée s'ajoute à l'éditeur comme une modification non enregistrée : le candidat enregistre ensuite comme d'habitude (bouton Enregistrer). | |
| R7 | Coût : **1 crédit par section** (EDIT-02). **Tout le CV : 2 crédits** (toutes les sections améliorables en une seule fois, voir la politique proposée). | Résumé : 1 crédit. Tout le CV : 2 crédits. |
| R8 | Crédits réservés au lancement, débités quand la proposition est prête, rendus si l'IA échoue (R8 du PRD). Un refus de la proposition (« Laisser comme avant ») ne rend pas le crédit. | |
| R9 | Une seule « autre proposition » gratuite par amélioration payée ; la suivante coûte de nouveau. | |
| R10 | Une section vide ne s'améliore pas : le bouton est remplacé par « Remplir d'abord cette section ». | Résumé vide. |
| R11 | Solde insuffisant : `INSUFFICIENT_CREDITS`, l'écran propose de recharger ; rien n'est perdu. | |
| R12 | Le texte de l'IA est dans la langue du CV. | CV en anglais, résumé en anglais. |

#### Refus

| Cas | Code | Ce que voit le candidat |
|---|---|---|
| Pas de CV global | `GLOBAL_CV_NOT_FOUND` | « Crée d'abord ton CV global. » |
| Section exclue ou inconnue | `CV_SECTION_NOT_IMPROVABLE` | (impossible depuis l'écran) |
| Section vide | `CV_SECTION_EMPTY` | « Remplis d'abord cette section. » |
| Solde insuffisant | `INSUFFICIENT_CREDITS` | « Il te manque 1 crédit. Recharger » |
| IA indisponible ou sortie refusée deux fois | `AI_UNAVAILABLE`, `AI_OUTPUT_REJECTED` | « L'amélioration n'a pas marché, ton crédit est rendu. » |

#### Scénarios d'acceptation

1. Awa (solde 4) améliore son résumé : la proposition s'affiche à côté de son texte, elle garde ; solde 3 ; l'éditeur indique une modification non enregistrée.
2. Awa demande une autre proposition : solde toujours 3. Une troisième proposition : solde 2.
3. Brice (solde 5) lance « Tout le CV » : titre, résumé, compétences, projets reçoivent une proposition chacune ; il en garde deux et laisse les autres ; solde 3.
4. L'IA ajoute « 5 ans d'expérience » absent du CV : la sortie est refusée, nouvelle tentative, puis remboursement ; solde inchangé.
5. Le bouton n'existe pas sur Expériences ni sur Formations.

### Politique de crédits (validée par le user le 2026-12-22)

Sans exagérer, trois leviers qui font payer au bon moment, sans rien retirer de gratuit :

| Levier | Pourquoi ça rapporte | Risque |
|---|---|---|
| **Tout le CV à 2 crédits** au lieu de 1 par section (jusqu'à 6 sections) | Le candidat fait une seule action plus chère au lieu d'hésiter section par section : panier moyen plus haut, coût IA quasi identique (un seul appel). | Écart avec le PRD (« 1 crédit par instruction »), à acter. |
| **Proposer l'amélioration juste après la création** du CV (carte sur l'écran du CV) | C'est le moment où le candidat est le plus motivé : il vient de voir son CV. | Aucun si la carte se ferme et ne revient pas. |
| **Bouton « Améliorer » dans les conseils gratuits du score** | Le conseil gratuit dit quoi améliorer, l'action payante le fait en un toucher. | Aucun ; les conseils restent gratuits. |
| **Une autre proposition gratuite** | Rassure (« si ça ne me plaît pas, je peux réessayer ») : plus de premiers achats. | Coût IA doublé sur ces cas, faible. |

À ne pas faire : faire payer les couleurs ou les modèles (le PRD les veut gratuits et ça frustrerait), bloquer l'aperçu derrière un paiement, ou un abonnement.

Ordre de grandeur : une amélioration de section coûte moins d'un franc CFA en IA (Gemini Flash, environ 1 500 jetons), pour un crédit vendu entre 70 et 100 FCFA (packs du Cameroun). La cible « coût IA inférieur à 30 % du revenu » reste très large.

### UC-048 Personnaliser l'apparence du CV

**En tant que** candidat, **je veux** choisir les couleurs, la police et l'espacement de mon CV **pour** qu'il me ressemble.

#### Règles

| # | Règle | Exemple |
|---|---|---|
| R1 | Réglages : **couleur principale** (titres, filets, bandeau), **couleur du texte**, **couleur de fond de la page**, **police** (4 au choix, embarquées dans le PDF), **taille du texte** (petite, normale, grande), **espacement** (serré, normal, aéré), **forme de la photo** (ronde, carrée). | Bleu nuit, texte gris foncé, fond crème, police Lato. |
| R2 | Chaque couleur se choisit dans une palette de 10 couleurs sûres, ou par un code libre (sélecteur de couleur). | |
| R3 | Lisibilité garantie : si le contraste entre le texte et le fond est sous le niveau WCAG AA (4,5:1), le réglage est refusé et l'écran propose la couleur la plus proche qui passe. Même contrôle entre la couleur principale et le fond (3:1). | Texte jaune sur fond blanc : refusé. |
| R4 | Les réglages s'appliquent à l'aperçu en direct, à l'aperçu du serveur, au PDF ; le Word ne garde que les couleurs et la police (sa mise en page reste simple). | |
| R5 | Gratuit (PRD §5 : changement de modèle à 0 crédit). | |
| R6 | Chaque modèle a ses réglages par défaut ; « Revenir aux réglages du modèle » les remet. Changer de modèle garde les réglages choisis par le candidat. | |
| R7 | Un seul jeu de réglages par compte (comme la mise en page), repris par les CV adaptés plus tard. | |
| R8 | Fond de couleur : le PDF le garde ; une mention dit que l'impression sur papier blanc reste lisible (couleur de fond légère conseillée). | |

#### Scénarios d'acceptation

1. Awa choisit le bleu nuit : l'aperçu change tout de suite, le PDF téléchargé a les titres en bleu nuit.
2. Awa met le texte en jaune clair sur fond blanc : refusé, l'écran propose un jaune foncé lisible.
3. Awa passe de « Moderne » à « Classique » : ses couleurs restent.
4. « Revenir aux réglages du modèle » remet les couleurs d'origine.

### Écrans

- **E08 CV global** : carte « Améliorer mon CV avec l'IA · 2 crédits » après la création ; conseils du score avec « Améliorer · 1 crédit ».
- **Éditeur** : bouton « Améliorer · 1 crédit » dans l'en-tête des sections améliorables ; feuille du bas E13 (consigne, suggestions rapides, avant et après, Garder ou Laisser, autre proposition).
- **Mise en page** : nouvel onglet **Style** (couleurs, police, taille, espacement, forme de la photo) à côté de Modèle, Format, Photo et Titres.

### Questions (toutes tranchées : propositions validées par le user le 2026-12-22)

| # | Question | Proposition |
|---|---|---|
| Q1 | Tout le CV à 2 crédits (écart au PRD) ? | Oui |
| Q2 | Une autre proposition gratuite par amélioration ? | Oui, une seule |
| Q3 | Les missions des expériences restent exclues ? C'est là que l'IA apporte le plus, sans toucher employeur ni dates. | Garder l'exclusion comme demandé, revoir après la bêta |
| Q4 | Couleurs libres en plus de la palette ? | Oui, avec le contrôle de contraste |
| Q5 | Polices proposées | Inter, Lato, Merriweather, Source Sans (libres, avec accents) |

## Partie 2 : technique

### UC-047 (fait le 2026-12-22, mode light, sans agents)

**Pas de seconde tâche gratuite** : un seul appel IA payé rend deux variantes. « Voir l'autre proposition » lit la seconde, sans nouveau débit.

**Le serveur n'applique jamais une proposition** au CV. Le front reprend les sections gardées dans l'éditeur, comme une modification non enregistrée, puis le candidat enregistre (R6).

| Pièce | Où |
|---|---|
| Règles (sections, coût, filtre anti-invention et longueur) | `Domain/Cv/CvImprovementRules.cs` (`CvSection`, `Parse`, `Credits`, `CheckFilled`, `Keep`, `Changes`) |
| Demande payante | `RequestCvImprovementCommand` : trouve le CV global, vérifie les sections, puis `RequestAiJobCommand` (kind `cv.improve`, 1 ou 2 crédits) |
| Exécution | `CvImproveExecutor` : `ICvAssistant.Improve`, `Keep` sur chaque variante, refus (`AI_OUTPUT_REJECTED`) si rien ne change, puis `SaveCvImprovementCommand` qui débite (`CompleteAiJobCommand`) |
| Lecture | `GetMyCvImprovementQuery` (une table, LINQ, filtrée par `user_id`) |
| Table | `cv_improvements` (id = id de la tâche, user_id, sections, content jsonb des variantes, schema_version, created_at), supprimée avec le CV global |
| Prompt | `cv-assistant/v2` : le texte du candidat dans `<donnees>`, la consigne dans `<consigne>`, sortie JSON imposée |

**Routes**

- `POST /api/v1/me/cv/improvements` : `Idempotency-Key`, limite `AiJobsPerUser`, réponse 202 `{ jobId, credits }`.
- `GET /api/v1/me/cv/improvements/{id}` : 404 si la proposition est absente ou appartient à un autre utilisateur.

**Refus** : `CV_SECTION_NOT_IMPROVABLE` (422), `CV_SECTION_EMPTY` (422), `INSUFFICIENT_CREDITS` (422), `CV_IMPROVEMENT_NOT_FOUND` (404).

**Front**

- `models/cvImprovement.ts` : coût, sections remplies, Garder par section, ouverture depuis l'état de navigation.
- `infra/ui/cv-improve/` : `useCvImprove` et `CvImproveSheetView`, la feuille du bas (ton, consigne, attente, avant et après, Garder).
- Bouton « Améliorer avec l'IA · 1 crédit » dans chaque section éligible de l'éditeur.
- Sur l'écran du CV : une carte « Améliorer mon CV avec l'IA · 2 crédits » (« Plus tard » mémorisé sur le téléphone) et un bouton sur le conseil « allonger le résumé ».

**Tests**

- 12 tests unitaires des règles.
- 3 tests E2E HTTP dans `GlobalCvTests` : parcours payant, refus, et accès par un autre compte.
- 7 tests front : modèle, thunk et lecture.

**Ouvert**

- m1 : la carte de l'écran du CV revient sur un autre téléphone, parce que « Plus tard » est mémorisé localement.
- Aucune vérification visuelle dans un navigateur.

### UC-048 (fait le 2026-12-22, mode light, sans agents)

**Un agrégat `CvStyle` par compte**, à côté de `CvLayout` : changer de modèle ne touche pas l'apparence (R6). Une couleur `null` est celle du modèle.

| Pièce | Où |
|---|---|
| Valeurs et contraste | `Domain/Documents/CvStyle.cs` : `CvFonts`, `CvTextSizes`, `CvSpacings`, `CvPhotoShapes`, `CvStyleSettings` (défaut : Lato, normal, normal, carrée, couleurs du modèle), `CvColors.Contrast` (WCAG 2), `CvStyle.Check` (texte 4,5:1 et couleur principale 3:1 sur le fond) |
| Écriture | `SaveCvStyleCommand`, gratuite, sans clé d'idempotence |
| Lecture | `GetMyCvStyleQuery` (SQL sur deux tables, filtré par `user_id`) ; `GetMyCvDocument` lit aussi l'apparence enregistrée |
| Tables | `cv_styles` (7 colonnes) et `cv_style_colors` (4 colonnes), 1-1, même agrégat et même repository |
| Rendu | `CvTheme.Of(template, style)` : couleurs, police, taille (±1 pt), espacement (×0,7 ou ×1,35), photo ronde (`CornerRadius`). Une couleur du modèle illisible sur le fond choisi prend la couleur du texte ; le texte de la colonne du modèle « moderne » passe au sombre si la couleur principale est claire |
| Polices | Inter, Merriweather et Source Sans 3 : TTF statiques, sous-ensemble latin (Fontsource, OFL), ressources embarquées ; Lato est fournie par QuestPDF |
| Word | couleurs, police (si elle est installée sur l'appareil) et fond de page (R4) |
| Suppression | `ForgetCvLayout` oublie aussi l'apparence quand le CV global est supprimé (UC-037) |

**Routes**

- `GET /api/v1/me/cv/style`.
- `PUT /api/v1/me/cv/style`.

**Refus** : `CV_STYLE_INVALID` (422), `CV_COLOR_UNREADABLE` (422), code couleur mal écrit (400).

**Front**

- `models/CvStyle.ts` : palettes de 10 couleurs, contraste, couleur refusée et proposition lisible la plus proche.
- Nouvel onglet Style dans Mise en page (`useStylePanel`, `StylePanelView`) : enregistrement aussitôt (400 ms après le dernier choix), « Revenir aux réglages du modèle ».
- L'aperçu du serveur se relit à chaque apparence enregistrée.
- `CvPaper`, l'aperçu en direct, suit la même apparence.
- Polices web (WOFF2) dans `public/fonts/cv`, chargées seulement quand un aperçu les utilise, puis gardées en cache par le service worker.

**Tests**

- 11 tests unitaires du domaine.
- 3 tests E2E nouveaux, et le test de suppression du CV étendu.
- 8 tests front.

**Vérifications et suites**

- Aperçus vérifiés en image : Merriweather sur fond crème, Source Sans sur fond sombre, photo ronde.
- Aucune vérification de l'écran dans un navigateur.
- m1 : sur la palette « Texte », le sélecteur de couleur natif garde le noir comme valeur de départ quand aucune couleur n'est choisie.
