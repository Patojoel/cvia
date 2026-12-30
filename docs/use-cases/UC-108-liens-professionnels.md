# UC-108 : liens professionnels (LinkedIn, GitHub, GitLab…)

Demande du user (2026-12-26) : « ajouter les liens LinkedIn, GitHub ou GitLab et autres, pour le portfolio, et sur le CV s'il le veut ou si l'offre le demande ». Mode light. Gratuit.

**En tant que** candidat, **je veux** enregistrer mes liens professionnels une seule fois **pour** les montrer sur mon portfolio, et sur mon CV quand je le veux ou quand l'offre les demande.

| # | Règle | Exemple |
|---|---|---|
| R1 | Les liens sont dans le CV global : 8 au plus, sans doublon. Une adresse `https` d'un vrai site, 300 caractères au plus (mêmes contrôles qu'un lien de projet, UC-101 R4). Le front complète `https://` quand il manque. | `linkedin.com/in/awa-sall` devient `https://linkedin.com/in/awa-sall` ; `javascript:` ou une adresse IP : refusé |
| R2 | Le site est reconnu par l'adresse : LinkedIn, GitHub, GitLab, Behance, Dribbble, YouTube, Instagram, Facebook, X, TikTok, sinon « Site web ». Le candidat ne choisit rien. | `gitlab.com/awa` : GitLab. `github.com.exemple.cm` : Site web |
| R3 | Chaque lien a un interrupteur « Montrer sur mes CV », allumé au départ. Éteint, le lien reste pour le portfolio et pour les offres qui le demandent. | |
| R4 | Le portfolio montre tous les liens, sauf si la rubrique « Liens » est cachée (UC-109). | |
| R5 | Un CV adapté montre les liens allumés, **et** ceux que l'offre demande : son texte cite le site, ou parle d'un portfolio ou d'un book. | « Merci de joindre votre GitHub » : GitHub apparaît, même éteint |
| R6 | L'offre demande un lien que le candidat n'a pas : la page du CV adapté le dit, avec le bouton pour l'ajouter. Rien n'est inventé. | « L'offre demande votre GitHub. » |
| R7 | Sur le CV (aperçu, PDF, Word), un lien s'écrit court, à la suite du contact, et s'ouvre d'un clic. | `linkedin.com/in/awa-sall` |
| R8 | À l'import d'un CV, les liens écrits dans le texte du fichier sont repris tels quels. L'assistant ne les écrit ni ne les corrige jamais. | |

**Scénarios.** S1 : lien LinkedIn allumé, il est sur le CV global, le PDF et le Word. S2 : GitHub éteint et une offre qui dit « profil GitHub apprécié », il est sur le CV adapté seulement. S3 : même offre sans GitHub enregistré, le conseil s'affiche. S4 : neuvième lien refusé. S5 : un CV enregistré avant ce changement se lit sans lien.

## Technique

- `CvDocument.Links : IReadOnlyList<CvLink>` (`init`, vide par défaut), `CvLink(string Url, bool OnCv)`. `SchemaVersion` passe à 3 ; aucune migration de données (jsonb), les anciens documents se lisent avec une liste vide.
- `CvLinkSites` (domaine) : `Of(url)` rend `linkedin`, `github`, `gitlab`, `behance`, `dribbble`, `youtube`, `instagram`, `facebook`, `x`, `tiktok` ou `website`, par l'hôte exact ou un sous-domaine ; `AskedBy(texte)` rend les sites cités par une offre, par mots entiers, plus `portfolio` (« portfolio », « portefolio », « book »).
- Contrôle de l'adresse partagé avec `PortfolioRules.Link` : `Domain/Cv/CvLinks.TryRead` (une seule règle, pas deux copies).
- `TailoringRules.Assemble` recopie les liens du CV global et allume ceux que l'offre demande. Aucun prompt ne les reçoit, aucune sortie IA ne les contient. Traduction, amélioration et copie les gardent tels quels.
- `GET /me/tailored-cvs/{id}` gagne `askedLinks: string[]` : ce que l'offre demande et que le CV n'a pas.
- PDF et Word : à la suite du contact, seulement `OnCv`. Un lien ne sort jamais avec un autre schéma que `https`.
- `CvPrivacy.ForPublic` garde les liens allumés.

## Front

- Éditeur du CV global et du CV adapté : bloc « Liens » dans l'étape Identité et contact. Un champ par lien, l'icône et le nom du site reconnus à la saisie, l'interrupteur « Montrer sur mes CV », « Ajouter un lien », « Retirer ».
- Aperçu `CvPaper` : même place et même forme que le PDF.
- Page du CV adapté : conseil R6 dans le bloc des conseils existant.

## Réalisation backend (2026-12-26) : précisions et écarts

- **Contrat** : `links: [{ url, onCv }]` dans tout `document` de CV (lectures et écritures). `onCv` vaut `true` s'il est omis. À l'écriture, `links` absent (ou `null`) garde les liens déjà enregistrés (CV global, CV adapté, brouillon ; à la confirmation d'un import, ceux lus dans le fichier) ; `[]` les retire. Un écran d'avant UC-108 n'efface donc rien.
- **Refus** : adresse non sûre, doublon (« www. », casse du chemin et « / » final ignorés) ou neuvième lien : 422 `CV_DOCUMENT_INVALID`.
- **Demande d'une offre** (`CvLinkSites.AskedBy`) : un site n'est demandé que si son nom suit « votre », « your », « profil », « lien (vers) », « link (to) » ou un verbe d'envoi (joindre, envoyer, fournir, partager, attach, include, send, share, submit, provide), avec au plus quelques mots de liaison, ou précède « profile », « account », « link », « url ». « portfolio » accepte aussi « requis », « exigé », « apprécié », « obligatoire », « souhaité », « required ». Ne comptent pas : un outil (CI, Actions, Pages, Copilot, Ads, API), les comptes de l'employeur ou de ses clients, « portfolio clients », « book » seul. X n'est reconnu que par « Twitter ».
- **Portfolio ou book demandé** : un site personnel, Behance ou Dribbble y répond.
- **`askedLinks`** : les sites demandés auxquels aucun lien du CV adapté ne répond, allumé ou éteint. Ordre : linkedin, github, gitlab, behance, dribbble, youtube, instagram, facebook, x, tiktok, portfolio.
- **Sites demandés (R5)** : à la lecture d'une offre (lien, texte collé, offre trouvée par une recherche), une règle sans IA lit le texte brut et garde les sites dans le jsonb de la fiche (`askedSites`, non écrit si vide, sans migration). `JobOffer.Fill` y ajoute, une fois pour toutes, ceux trouvés dans la fiche : aucune lecture ne refait cette recherche (audit du 2026-12-26, I1). Une offre enregistrée avant ce jour n'a donc pas de sites demandés. La correction de la fiche (UC-053) garde le champ. Il ne sort pas en HTTP et n'entre ni dans un prompt ni dans l'empreinte d'un score.
- **Bruit des pages web** : sur le texte brut, une phrase ne compte que si elle parle d'envoi, d'exigence ou de candidature, et n'est pas un menu ou un bouton (suivre, partager, se connecter, s'inscrire, importer, postuler avec LinkedIn). Aucune isolation du contenu de l'annonce (JSON-LD, article) n'existe : c'est la page entière, limitée à 15 000 caractères. « Apply with your LinkedIn profile » est un bouton et ne compte pas ; « Send your CV with your LinkedIn profile » est une demande et compte.
- **Bornes** : la détection examine 20 000 caractères au plus, la lecture des adresses d'un ancien CV 50 000 ; une expression qui dépasse 100 ms vaut « rien trouvé ».
- **Mise à jour (UC-067)** : un lien ajouté par la mise à jour et demandé par l'offre arrive allumé. Un lien déjà sur le CV adapté garde son interrupteur, même demandé : on ne sait pas distinguer un choix du candidat.
- **Import** : une adresse sans « https:// » n'est reprise que si elle commence par « www. », mène à un profil d'un site connu, à une page hébergée (github.io, gitlab.io, vercel.app, netlify.app) ou suit « Portfolio : » ou « Site web : ». « http:// » est ignoré. Une image ne donne aucun lien ; un lien caché derrière un mot (« mon LinkedIn ») n'est pas lu.
- **Mise à jour d'un CV adapté (UC-067)** : les nouveaux liens du CV global s'ajoutent, avec leur interrupteur.
- **Portfolio public (R4)** : fait avec UC-110. La page publique d'un CV ne montre que les liens allumés.
- **Démo** : le backend n'a pas de seed de CV ; les liens fictifs sont dans `CvIa.Api.http`.

