# UC-116 à UC-118 : créer son portfolio, le retrouver, six modèles animés

Remplace le parcours de `UC-109-110-site-portfolio.md` (UC-109 R1, R2 et R8, et tous les écrans du candidat). L'adresse, la mise en ligne et la vie privée (UC-110) ne changent pas. Maquette validée par le user le 2026-12-28, **parcours A et les six modèles** : `docs/maquettes/portfolio-2026-12-28/` (ouvrir `index.html`), en ligne : https://claude.ai/artifact/ME4ejanLdWBxkiTKYWASKA. Mode light. Gratuit : seul le texte écrit par l'IA coûte 1 crédit (UC-102).

## UC-116 Créer son portfolio pas à pas

**En tant que** candidat, **je veux** être guidé la première fois **pour** finir sur mon portfolio affiché en entier.

| # | Règle |
|---|---|
| R1 | Le parcours guidé s'ouvre tant que le compte n'a aucune réalisation et n'a jamais mis de site en ligne. Ensuite, « Mon portfolio » s'ouvre directement. |
| R2 | Trois étapes, dans le layout des parcours à finir : **Style**, **Réalisations**, **Mon site**. « Retour » revient d'une étape, la croix quitte sans rien perdre. |
| R3 | Style : un grand aperçu animé avec les données du CV. Tant qu'il n'y a aucune réalisation, des photos d'exemple le remplissent et la phrase « Les photos sont des exemples » le dit. Elles ne sont jamais enregistrées ni mises en ligne. Le modèle conseillé d'après le métier est choisi au départ. |
| R4 | Réalisations : on commence par les photos (5 au plus), puis un nom. Le texte, le rôle, l'année, le lieu et les liens sont facultatifs. La réalisation ajoutée est montrée dans la liste, avec l'annonce « Réalisation ajoutée ». |
| R5 | Une photo qui échoue n'efface pas la réalisation : elle reste à renvoyer, avec un bouton « Renvoyer ». |
| R6 | Mon site : le portfolio s'affiche en entier, avec son adresse et « Mettre en ligne ». Sans réalisation, le bouton est remplacé par « Ajouter une réalisation » (UC-110 R4 demande un projet). |

## UC-117 Mon portfolio, une seule page

**En tant que** candidat, **je veux** tout changer depuis une seule page **pour** toujours voir le résultat.

| # | Règle |
|---|---|
| R1 | « Voir mon portfolio » l'ouvre dans une fenêtre par-dessus la page, jamais dans une autre page : Fermer, adresse, Ordinateur ou Téléphone (sur ordinateur), Partager. |
| R2 | Quatre lignes sous le grand aperçu : Réalisations, Style, Textes, Adresse. Chacune s'ouvre par-dessus la page (feuille du bas sur téléphone, fenêtre au centre sur ordinateur). |
| R3 | Style : modèle et couleurs. Textes : phrase d'accueil, présentation, rubriques affichées (à propos, parcours, compétences, liens). Adresse : adresse, numéro affiché, visible sur Google, copier, partager, QR code, ajouter à mon CV, retirer du web. |
| R4 | Chaque action réussie s'annonce (toast en bas à droite), sa fenêtre se ferme et l'aperçu montre le changement. Dans le parcours guidé, l'étape cochée et « Votre portfolio est en ligne » le disent déjà : pas de toast en plus. Une adresse gardée avant la mise en ligne reste sur l'appareil, et l'annonce le dit (« gardée pour la mise en ligne »). |
| R5 | Les anciennes adresses de pages (`/templates`, `/appearance`, `/intro`, `/projects`, `/publish`, `/online`) mènent à « Mon portfolio ». |

## UC-118 Six modèles animés

| # | Règle |
|---|---|
| R1 | Six modèles, ouverts à tous les métiers : `kiosque`, `mosaique`, `defile`, `sommaire`, `studio`, `fil`. Départ : `mosaique` (« Tous les métiers »). |
| R2 | Six couleurs : `soleil`, `lagune`, `hibiscus`, `craie`, `nuit`, `foret`. Changer de modèle remet sa couleur de départ. **Le choix de l'écriture disparaît** : chaque modèle a la sienne. |
| R3 | Aucune photo de réalisation dans l'accueil du site : seulement le nom, la phrase d'accueil et le portrait du CV. |
| R4 | Une photo remplit son cadre si la coupe en retire 30 % au plus en hauteur et 12,5 % en largeur (les bords d'une capture d'écran portent du texte) ; sinon elle est montrée entière sur un fond. Sa place est réservée avant son arrivée : la page ne saute pas. |
| R5 | Les animations s'arrêtent si l'appareil demande moins de mouvement ; le site reste complet sans elles. |
| R6 | Rien n'est perdu. Modèles : `atelier` devient `kiosque`, `grille` `mosaique`, `console` `fil`, `chantier` et `revue` `sommaire`, `pellicule` `studio`. Couleurs : `terre` et `chantier` deviennent `soleil`, `encre` `craie`, `bissap` `hibiscus` ; `lagune` et `nuit` restent. |

**Scénarios.** S1 : premier passage, style choisi, une réalisation avec deux photos, mise en ligne, le visiteur voit le site. S2 : deuxième visite, la page « Mon portfolio » s'ouvre. S3 : la deuxième photo échoue, elle se renvoie. S4 : une photo en hauteur dans un cadre large est montrée entière. S5 : un ancien portfolio `atelier` et `terre` s'ouvre en `kiosque` et `soleil`, avec ses projets et ses images. S6 : une adresse de page supprimée mène à « Mon portfolio ».

## Technique

**Tables.** `portfolio_styles` perd `font` (3 colonnes). `portfolio_images` gagne `width` et `height` (7 colonnes), lues dans l'image refaite par le serveur ; pour les images déjà là, la migration les lit dans l'en-tête WebP. Migration `PortfolioModels` : codes de modèle et de couleur convertis, contraintes refaites. `Down` : codes ramenés aux anciens, écriture de départ du modèle.

**Contrat.** `GET` et `PUT /me/portfolio`, `GET /public/portfolios/{address}` : `font` retiré ; chaque projet a `images: [{ id, width, height }]` à la place de `imageIds`. Aucune route nouvelle.

**Front.**

- Site public (`modules/public/portfolio-site`) : une vue par modèle, un moteur d'animation commun (`infra/ui/site/siteMotion.ts`, lancé par `SiteFrame`), qui dit quand un élément est vu ; les mouvements sont décrits dans `styles/`, une feuille par modèle. Les six feuilles arrivent ensemble, seule l'écriture du modèle affiché se charge (`siteFonts.ts`). Règle R4 : `models/framing.ts`.
- Candidat (`modules/candidate/portfolio`) : route `cvs/portfolio/create` (parcours guidé, hors du tableau de bord) et `cvs/portfolio` (la page). `models/portfolioJourney.ts` décide lequel s'ouvre (UC-116 R1). Les fenêtres sont dites par l'adresse (`?open=`, `?project=`) : « Retour » du navigateur les ferme. Elles utilisent `components/ui/modal.tsx` (feuille du bas sur téléphone, fenêtre au centre sur ordinateur) ; `ModalActions` garde l'action visible en bas.

**Sécurité** (`backend-security`, 2026-12-30 : 0 critique, aucune fuite entre comptes ; les deux constats sont corrigés).

- Envoi d'images (défaut plus ancien que cette refonte) : l'image était refaite pendant la transaction. Un seul compte qui en envoyait 200 d'un coup bloquait l'API 42 s pour tous. `AddPortfolioImage` et `UploadCvPhoto` la refont maintenant sans connexion ouverte, un conflit ne la refait plus, et un compte en envoie deux à la fois au plus (429, à renvoyer 5 s plus tard ; `RateLimiting:ImageUploadsAtOncePerUser`). Même mesure après correction : 0,3 s au plus. L'écran envoie les photos une par une, rien n'y change.
- Limites manquantes : lire ses images (600 par minute, `RateLimiting:MyImagesPerUserPerMinute`) ; retirer un projet, une image, le site ou tout le portfolio compte dans les 300 modifications par heure.
