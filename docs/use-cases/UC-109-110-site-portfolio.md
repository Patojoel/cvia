# UC-109 et UC-110 : le portfolio devient un site

**Remplacé en partie le 2026-12-28** par `UC-116-118-portfolio-parcours-et-modeles.md` : les modèles, les couleurs et l'écriture (UC-109 R1, R2, R8) et tous les écrans du candidat. L'adresse, la mise en ligne et la vie privée (UC-110) restent valables ici.

Remplace l'allure et le partage du portfolio de `UC-100-102-page-publique-portfolio.md` (UC-101 R2, et UC-100 pour le portfolio ; le lien d'un CV ne change pas). Maquettes validées par le user le 2026-12-26 : `docs/maquettes/portfolio/` (ouvrir `index.html`), en ligne : https://claude.ai/artifact/NjUFFEEPHqmWfaRwEfbQXi. Mode light. Gratuit : seule la description par l'assistant coûte 1 crédit (UC-102).

## UC-109 Choisir l'allure de son site

**En tant que** candidat, **je veux** choisir un modèle de site et ses couleurs **pour** montrer mes réalisations comme sur un vrai site.

| # | Règle |
|---|---|
| R1 | Six modèles, ouverts à tous les métiers : `atelier`, `grille`, `console`, `chantier`, `pellicule`, `revue`. L'application conseille celui qui va au métier du CV et le place en premier. |
| R2 | Six couleurs (`terre`, `encre`, `lagune`, `chantier`, `nuit`, `bissap`) et quatre écritures (`nette`, `affiche`, `revue`, `ronde`). Changer de modèle remet sa couleur et son écriture de départ ; le candidat les change ensuite comme il veut. |
| R3 | Quatre rubriques se cachent : à propos, parcours, compétences, liens. Une rubrique cachée n'est pas envoyée au visiteur. L'accueil, les projets et le contact restent. |
| R4 | Le parcours (poste, entreprise, ville, dates ; diplôme, école, année), les compétences, les liens (UC-108), le nom, le métier, la ville et le contact viennent du CV global au moment de la visite. Les missions ne sont pas montrées. |
| R5 | Une phrase d'accueil facultative (100 caractères). Vide : le métier du CV. La présentation (600 caractères) garde sa règle : vide, le résumé du CV. |
| R6 | Un projet gagne deux champs facultatifs : année (20 caractères, « 2024 à 2026 » accepté) et lieu ou client (80 caractères). |
| R7 | Chaque projet a sa page : titre, description, rôle, année, lieu, images en grand, liens, projet suivant. |
| R8 | Rien n'est perdu : les projets, images et textes déjà enregistrés sont gardés. Les anciens modèles deviennent : général `atelier`, designer `grille`, développeur `console`, architecture `chantier`, photo et vidéo `pellicule`, communication `revue`. |
| R9 | Limites inchangées : 12 projets, 5 images et 3 liens par projet. |

## UC-110 Mettre son site en ligne

**En tant que** candidat, **je veux** une adresse à mon nom **pour** la mettre sur ma carte et mon CV.

| # | Règle | Exemple |
|---|---|---|
| R1 | L'adresse est `<domaine>/portfolio/<nom>` (décision du user). Le nom est proposé d'après le nom du CV et se change. | `exemple.cm/portfolio/mireille-etoa` |
| R2 | 3 à 40 caractères : lettres sans accent, chiffres, tirets ; pas de tiret au début, à la fin ni double. Les accents et espaces saisis sont convertis. | « Éto'o Paul » donne `etoo-paul` |
| R3 | Une adresse sert à un seul compte. Prise : la suivante libre est proposée. Les noms qui feraient passer un site pour le service sont réservés : `admin`, `support`, `paiement`, `notchpay`… même au milieu d'une adresse, et tout ce qui contient `cvia`. Pour eux, rien n'est proposé. | `mireille-etoa-2` |
| R4 | Mettre en ligne demande un CV global et un projet. Retirer le site le ferme tout de suite (404) ; l'adresse reste réservée au compte. Changer d'adresse ferme l'ancienne et la libère. | |
| R5 | Le site est caché des moteurs de recherche au départ. Un interrupteur l'autorise, avec la phrase « Toute personne qui cherche votre nom pourra trouver ce site ». | |
| R6 | Le bouton WhatsApp et le numéro sont cachés tant que le candidat ne les allume pas. Jamais montrés : date de naissance, nationalité, situation familiale, référents. | |
| R7 | Supprimer le CV global ou le compte ferme le site ; supprimer le compte libère l'adresse. | |
| R8 | Adresse inconnue, site retiré et compte en cours de suppression répondent pareil : 404. | |

**Scénarios.** S1 : première mise en ligne avec l'adresse proposée, un visiteur sans compte lit le site. S2 : adresse prise par un autre, 409 et une autre proposée. S3 : site retiré, 404, puis remis en ligne à la même adresse. S4 : rubrique parcours cachée, la réponse publique n'a aucun poste. S5 : téléphone éteint, absent de la réponse. S6 : sans projet, refus `PORTFOLIO_NOT_READY`.

## Technique

**Tables** (7 colonnes au plus, `user_id` partout)

| Table | Colonnes |
|---|---|
| `portfolios` | `user_id`, `template`, `headline` (ajoutée), `intro`, `updated_at`, `version` |
| `portfolio_styles` | `user_id` (clé), `palette`, `font`, `hidden_sections text[]` |
| `portfolio_project_facts` | `project_id` (clé), `user_id`, `year`, `place` |
| `portfolio_sites` | `user_id` (clé), `address` (unique), `shows_phone`, `is_listed`, `published_at` (vide : hors ligne), `version` |

Migration : convertit les six anciens codes de modèle, crée les styles de départ, ajoute les tables. `public_links` ne garde que les CV : les liens de portfolio ouverts sont supprimés (aucun n'est en production) et la contrainte passe à `kind = 'cv'`.

**Routes du candidat**

- `GET /me/portfolio` : `{ template, palette, font, hiddenSections, headline, intro, projects: [{ id, title, role, year, place, description, links, imageIds }], site: { address, isOnline, showsPhone, isListed } | null, suggestedAddress, isSaved }`. `isSaved` : l'apparence a déjà été enregistrée ; sinon, l'écran choisit d'office le modèle conseillé. `hiddenSections` : `about`, `path`, `skills`, `links`.
- `PUT /me/portfolio` `{ template, palette, font, hiddenSections, headline, intro }`.
- `PUT /me/portfolio/projects/{id}` : ajoute `year` et `place`.
- `PUT /me/portfolio/site` `{ address, showsPhone, isListed }` : met en ligne ou change les réglages. 409 `PORTFOLIO_ADDRESS_TAKEN`, 422 `PORTFOLIO_ADDRESS_INVALID`, 409 `PORTFOLIO_NOT_READY`.
- `DELETE /me/portfolio/site` : retire du web, garde l'adresse.
- `GET /me/portfolio/addresses/{address}` : `{ address, isFree, suggestion }`, limité par compte. `address` est l'adresse demandée, telle quelle.

**Routes publiques**, sans compte, limitées par adresse IP comme UC-100 : `GET /public/portfolios/{address}`, `/photo`, `/images/{imageId}`. Réponse : `{ language, hasPhoto, isListed, template, palette, font, identity: { fullName, headline, city, phone, email }, headline, intro, skills, experiences: [{ title, company, city, start, end }], educations: [{ degree, school, city, year }], links: [{ url, site }], projects: [{ id, title, role, year, place, description, links, imageIds }] }`. `links[].site` est le code de `CvLinkSites.Of` (`linkedin`, `website`…) ; tous les liens du CV global, allumés ou non (UC-108 R4), sauf rubrique cachée. `X-Robots-Tag: noindex` tant que `isListed` est faux.

## Front

- **Module `modules/public/portfolio-site`** : `models/PortfolioSite.ts` (contenu montré), `models/siteStyle.ts` (modèles, couleurs, écritures, valeurs de départ, conseil d'après le métier), `infra/ui/site/PortfolioSite.tsx` et un composant par modèle, `infra/ui/project/SiteProject.tsx`. Ces composants servent au site public **et** à l'aperçu dans l'application : ils se mesurent à leur cadre (`@container`), jamais à l'écran.
- **Routes** : `/portfolio/:address` et `/portfolio/:address/:project` (nom du projet en clair), hors `AppShell`, sans session, paquet JS à part ; une seule écriture chargée. Titre de page « Nom, métier » ; `noindex` posé quand `isListed` est faux. Site absent : « Cette page n'est plus disponible ».
- **Écrans du candidat** (maquettes) : Mon site ; Choisir un modèle (vignettes avec le vrai contenu, modèle conseillé en premier) ; Apparence (Modèle, Couleurs, Écriture, Rubriques, aperçu immédiat) ; Un projet (année, lieu) ; Mettre en ligne ; En ligne (QR code, copier, partager, retirer).
- **Première mise en ligne** : proposer « Ajouter l'adresse à mon CV » (un lien de UC-108).
- Les textes du site suivent la langue du CV.
- Contrastes AA pour les 36 couples modèle et couleur ; `prefers-reduced-motion` respecté ; images en chargement paresseux avec leurs dimensions réservées.

## Reporté

- Aperçu du lien dans WhatsApp et les réseaux (balises Open Graph) : demande que l'hébergeur ou l'API serve ces balises ; avec le déploiement.
- Garder une adresse libérée pour son ancien titulaire (audit, I3) : aujourd'hui, un autre compte peut la prendre tout de suite et recevoir ses visiteurs. À décider par le user (conseillé : 90 jours).
- Un interrupteur « Montrer mon e-mail » (audit, I4) : l'e-mail et la ville du CV sont toujours publics ; l'écran « Mettre en ligne » le dit. À décider par le user (une septième colonne `shows_email`).
- Signaler un site et le retirer depuis l'administration : **avant l'ouverture au public**, car un site peut maintenant apparaître sur Google sous notre domaine.
