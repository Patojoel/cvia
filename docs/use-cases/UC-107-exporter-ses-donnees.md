# UC-107 : télécharger ses données

**Statut** : terminé le 2026-12-25 (back et front, mode light). Source : PRD E20 (« mes données ») et §8 (export des données personnelles). Le user a demandé de prendre les options recommandées jusqu'à la fin du MVP.

En tant que candidat, je veux télécharger tout ce que le service garde sur moi, pour le vérifier ou le garder.

## Règles

| # | Règle | Exemple |
|---|---|---|
| R1 | Une archive ZIP : un fichier JSON avec tout ce qui appartient au compte, ses photos et les images de son portfolio, et une notice en langage simple, dans la langue du compte. | `mes-donnees-cv-ia.zip` |
| R2 | Rien d'un autre compte : ni le parrain, ni un filleul, ni l'admin qui a corrigé un solde. | |
| R3 | Aucun secret : ni jeton, ni empreinte, ni adresse de notification. | |
| R4 | Une table ajoutée plus tard est exportée, ou écartée en disant pourquoi : un test échoue sinon. | |
| R5 | Gratuit, 5 fois par heure au plus. | le 6e répond 429 |

## Technique

- `GET /api/v1/me/data-export`, `application/zip`, `Cache-Control: no-store`. Module `DataExport`, sans table. `SqlMyDataArchive` écrit l'archive section par section et image par image dans un fichier temporaire, effacé à la fin de l'envoi : la mémoire ne dépend pas de la taille du compte.
- Un seul export à la fois sur le serveur (`DataExportLimit`). Les suivants attendent 20 s, puis reçoivent un 503 qui dit de réessayer.
- R3 et R4 : la liste des colonnes exportées est figée dans `tests/CvIa.IntegrationTests/Http/MyDataExport.columns.txt`. Une nouvelle colonne fait échouer un test tant qu'on n'a pas choisi de l'exporter ou de l'écarter.

### Limites connues

- Le commentaire d'une correction de crédits et le journal d'administration ne sont pas dans l'archive : une demande d'accès à ces lignes se traite à la main.
- La session suffit, sans nouveau code : elle donne déjà accès à tout dans l'application.

## Front (E20)

- Dans le profil, groupe « Mes données » : une ligne « Télécharger mes données » (« CV, offres, crédits et photos dans un fichier »), au-dessus de « Supprimer mon compte ». Un appui lance le téléchargement ; pendant l'attente, la mascotte et « On rassemble vos données » (`pendingLabel`) ; un échec dit quoi faire.
- Même mécanique de téléchargement que le PDF du CV.
