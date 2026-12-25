# UC-100 à UC-102 : page publique, portfolio, description d'un projet

> Source : PRD SHARE-02, PORT-01 et PORT-02 (écrans E23 et E24). Choix pris sans validation écran par écran (consigne du user du 2026-12-25 : enchaîner avec les options recommandées jusqu'à la fin du MVP).
> Statut : terminé le 2026-12-25 (back et front, mode light).

## UC-100 Page publique d'un CV ou du portfolio (SHARE-02)

**En tant que** candidat, **je veux** une adresse et un QR code qui montrent mon CV **pour** le donner à un recruteur sans envoyer de fichier. Gratuit.

| # | Règle | Exemple |
|---|---|---|
| R1 | Une page (CV global, un CV adapté ou le portfolio) a un seul lien. Le redemander rend le même, avec le nouveau choix pour le téléphone. | |
| R2 | La page montre la version du moment, pas une copie figée. | le CV corrigé ce soir est à jour demain |
| R3 | Jamais montrés : date de naissance, nationalité, situation familiale, référents. Le téléphone est masqué, sauf si le candidat le montre. L'e-mail reste. | |
| R4 | Le lien se ferme à tout moment. Lien fermé, adresse inconnue et compte en cours de suppression répondent pareil : 404. Rouvrir donne une autre adresse. | |
| R5 | Supprimer le CV global ferme sa page et celle du portfolio. | |
| R6 | Partager le portfolio ne partage pas le CV : sa page n'a pas de PDF. | |
| R7 | Aucune page n'entre dans un moteur de recherche (`X-Robots-Tag: noindex`). | |

**Technique.** `GET /me/public-links`, `PUT /me/public-links/{id}` `{ kind, tailoredCvId?, showsPhone }` → `{ id, token, showsPhone }`, `DELETE /me/public-links/{id}`. Sans compte : `GET /public/{token}` (22 caractères, 128 bits), `/photo`, `/images/{id}`, `/document.pdf`, limités par adresse IP. Table `public_links`. Abonné `sharing.close_cv_links` à `cv.global_cv_deleted`.

## UC-101 Portfolio (PORT-01)

**En tant que** candidat, **je veux** une page avec mes réalisations **pour** montrer ce que je sais faire. Gratuit.

| # | Règle | Exemple |
|---|---|---|
| R1 | Le nom, le métier, la ville, le contact et les compétences viennent du CV global ; sans présentation écrite, son résumé sert. | |
| R2 | Six modèles : développeur, designer, communication, architecture et BTP, photo et vidéo, général. | |
| R3 | 12 projets au plus : titre obligatoire ; rôle, description (1 200 caractères) et 3 liens en option. | |
| R4 | Un lien est une adresse `https` d'un vrai site. | `javascript:`, une adresse IP : `PORTFOLIO_LINK_INVALID` |
| R5 | 5 images par projet, 2 Mo chacune à l'envoi ; le serveur les refait en WebP de 1 600 px au plus, sans lieu ni appareil. | |
| R6 | La page publique demande au moins un projet et un CV global. | |

**Technique.** `GET/PUT/DELETE /me/portfolio`, `PUT/DELETE /me/portfolio/projects/{id}`, `PUT/DELETE /me/portfolio/projects/{id}/images/{imageId}` (multipart, champ `image`), `GET /me/portfolio/images/{id}`. Tables `portfolios`, `portfolio_projects`, `portfolio_images`.

## UC-102 Description d'un projet par l'assistant (PORT-02)

**En tant que** candidat, **je veux** une description écrite avec mes réponses **pour** ne pas rester devant une page vide.

- R1 : 1 crédit, réservé au clic, rendu en cas d'échec.
- R2 : un nombre, un nom, un diplôme, une durée ou un lien que le candidat n'a pas donné : texte refusé.
- R3 : le texte est **proposé**. Le candidat le relit, le corrige et l'enregistre lui-même ; le serveur ne l'écrit jamais dans le portfolio.

**Technique.** `POST /me/portfolio/descriptions` `{ id, title, role, notes (30 à 1 500 caractères), language }` + `Idempotency-Key` → 202 ; `GET /me/portfolio/descriptions/{id}` (`writing`, `ready`, `failed`). Table `project_descriptions`, tâche `portfolio.describe`.

## Front

**Modules** : `modules/candidate/portfolio` et `modules/candidate/sharing` ; un nouvel espace `modules/public` pour la page sans compte.

- **Partager (UC-100)** : sur le CV global, sur un CV adapté prêt et sur le portfolio, une action « Partager par un lien ». Panneau du bas (`sheet`) : interrupteur « Montrer mon téléphone » (éteint), bouton « Créer le lien ». Lien ouvert : QR code (SVG, à afficher en grand ou à télécharger en PNG pour l'imprimer), « Copier le lien », « Partager » (`navigator.share`, sinon WhatsApp `https://wa.me/?text=`), « Voir la page », « Fermer le lien » avec confirmation qui dit que l'adresse ne servira plus. Dire en une phrase ce qui n'est jamais montré.
- **Page publique `/p/:token`** : hors `AppShell`, sans session ni appel à `/me`, paquet JS à part, `<meta name="robots" content="noindex">`. CV : la feuille `CvPaper` déjà existante, puis « Télécharger le PDF » en bas. Portfolio : en-tête (photo, nom, métier, ville, présentation, contact), projets, compétences ; l'allure suit le modèle. Images en chargement paresseux avec leurs dimensions réservées, vues en grand au toucher. Lien fermé : « Cette page n'est plus disponible », sans autre détail. Langue de la page : celle du CV.
- **Portfolio (E23)** : accès depuis l'espace « Mes CV » et une tuile d'accueil. Un écran avec le choix du modèle, la présentation, la liste des projets (« 3 sur 12 ») et l'état du lien public ; un écran par projet (titre, rôle, description, liens, images). Action principale : « Voir et partager ».
- **Images** : réduites sur le téléphone avant l'envoi (WebP ou JPEG, 1 600 px, moins de 2 Mo), envoyées une par une avec un état par image ; un échec garde l'image et propose « Renvoyer ».
- **Description par l'assistant (UC-102)** : sous le champ description, « Faire écrire la description », « 1 crédit » sur le bouton. Le candidat dit ce qu'il a fait (30 caractères au moins, exemple dans l'aide) ; le texte proposé s'affiche avec « Utiliser ce texte » et « Garder le mien ».
- Codes à traduire : `PUBLIC_LINK_NOT_FOUND`, `PORTFOLIO_*`, `PROJECT_DESCRIPTION_NOT_FOUND`, `AI_TOO_MANY_REJECTIONS`.
