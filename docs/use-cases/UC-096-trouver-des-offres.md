# UC-096 : trouver des offres qui correspondent à son CV

**Statut** : terminé le 2026-12-25 (back et front, mode light). Métier et écrans validés par le user le même jour (maquettes 7 à 12).
**Module** : `JobOffers`. **Prépare** ALERT-01 (alertes d'offres).
**Demande du user (2026-12-25)** : « utilise Apify pour trouver les offres d'emploi qui correspondent au CV adapté ou au CV global ; pour tel nombre de crédits, on peut rechercher les offres pour lui ».
**Coût en crédits** : **2 crédits par recherche** (proposition, Q1). **Périmètre critique** : oui (crédits, texte non fiable, liens externes, données envoyées à un fournisseur).

**En tant que** candidat, **je veux** que l'application cherche des offres proches de mon CV, **pour** postuler sans parcourir dix sites.

## Ce qui a été mesuré (2026-12-25)

Quatre métiers cherchés avec Apify (`kaix/google-jobs-scraper`, offres rassemblées par Google) :

- **Comptable et infirmier** : environ 10 offres en 18 secondes. **Chauffeur** : une recherche a dépassé 60 secondes. **Couturier** : aucune offre.
- **Coût** : environ 0,005 $ par recherche. L'offre gratuite d'Apify (5 $ par mois) en couvre environ 1 000.
- **Contact** : 2 offres sur 10 (comptable) et 1 sur 10 (infirmier) donnent une adresse e-mail. Presque toujours, on postule donc **sur la page de l'annonce**.
- **Texte** : de 98 à 6 138 caractères. Une annonce très courte ne suffit pas pour adapter un CV.

# Partie 1 : métier

| # | Règle (refus d'abord) | Exemple |
|---|---|---|
| R1 | Moins de 2 crédits : la recherche ne part pas. On dit combien il manque et on propose de recharger. | « Il vous manque 1 crédit » |
| R2 | Sans CV, pas de recherche : on propose de créer son CV. | |
| R3 | **Aucune offre trouvée, ou service en panne : les 2 crédits sont rendus**, et on le dit. | couturier à Kribi |
| R4 | Le candidat part de son **CV global** ou d'un **CV adapté**. Les métiers de ce CV sont proposés, et un champ libre reste dessous : « Un autre métier ? Écrivez-le ici ». Même chose pour la ville. | |
| R5 | Une recherche donne 10 offres au plus, de moins de 30 jours. Les doublons sont regroupés. | |
| R6 | Les offres sont rangées en **Très proche**, **Proche** et **Éloigné**, avec une raison en une phrase tirée du CV. Pas de nombre dans la liste : le vrai score (UC-094) se calcule quand on ouvre l'offre. | « Demande Sage et 2 ans, comme dans votre CV » |
| R7 | Chaque offre montre sa source et sa date, et garde le lien « Voir l'annonce ». | |
| R8 | Ouvrir une offre l'ajoute à « Mes offres », gratuitement. On peut alors adapter son CV ou postuler, comme pour une offre collée. | |
| R9 | Une offre au texte trop court le dit, et propose de coller le texte complet de l'annonce (UC-050). | |
| R10 | La même recherche refaite dans les 24 heures rouvre les mêmes offres, sans crédit. | |
| R11 | La recherche continue si on quitte l'écran. Le résultat attend dans « Mes offres ». | |
| R12 | **Seuls le métier et la ville partent chez Apify.** Ni nom, ni contact, ni CV. | |
| R13 | 10 recherches par jour et par personne. Quand le budget du mois est atteint, la recherche est indisponible et aucun crédit n'est pris. | |

## Déroulement

1. Le candidat touche « Trouver des offres », depuis « Nouvelle offre », un CV adapté ou l'accueil.
2. Il choisit le CV, le métier et la ville. Le bouton affiche « Chercher, 2 crédits ».
3. La mascotte cherche. Il peut quitter l'écran.
4. Il lit la liste rangée, ouvre une offre, voit son score, puis adapte son CV ou postule.

## Scénarios

1. **R1** : étant donné 1 crédit, quand il touche « Chercher », alors rien ne part et il lit combien il manque.
2. **R3** : étant donné aucune offre à Kribi, quand la recherche finit, alors son solde est le même qu'avant et on propose tout le Cameroun.
3. **R6** : étant donné un CV d'aide-comptable, quand les offres arrivent, alors « Assistant comptable » passe avant « Chef comptable, 10 ans ».
4. **R10** : étant donné une recherche faite ce matin, quand il la refait ce soir, alors il voit les mêmes offres et son solde ne change pas.
5. **R12** : étant donné une recherche, quand on regarde ce qui part chez Apify, alors il n'y a que le métier, la ville et le pays.

## Hors périmètre

Alertes automatiques (ALERT-01), postuler à plusieurs offres d'un coup, recherche hors du Cameroun.

## Risque à trancher

Apify lit les résultats d'emploi de Google. Les conditions de Google n'autorisent pas la lecture automatique, et le PRD parle de « flux publics autorisés » (ALERT-01). Conséquence possible : la source se ferme du jour au lendemain. Ce qui limite le risque : la source est derrière un port (on peut en changer), on montre toujours la source et le lien, et on ne recopie pas les annonces en public. **À revoir avec un conseil juridique avant l'ouverture au public.**

# Partie 2 : technique

| Élément | Choix proposé |
|---|---|
| Port | `IJobSearchProvider.Find(métier, ville, pays, langue)`, adapter `ApifyJobSearchProvider`. Appel direct à l'API d'Apify : 60 secondes et 0,02 $ au plus par recherche. Sans clé, la fonction est cachée |
| Tâche | une tâche IA comme les autres : crédits réservés, débités au succès, rendus sinon. `Idempotency-Key` requis. Une seule nouvelle tentative |
| Tri | un seul appel IA pour toute la liste : niveau et raison, avec une ligne du CV citée. IA en panne : les offres s'affichent par date, sans niveau |
| Tables | `job_searches` (métier, ville, CV de départ) et `job_search_results` (offre en `jsonb`, niveau, raison), avec `user_id`. Effacées après 30 jours |
| Routes | `POST /job-searches` (202 et id de tâche), `GET /job-searches/{id}`, `GET /job-searches`, `POST /job-searches/{id}/results/{resultId}/offer` |
| Sécurité | texte d'annonce nettoyé et traité comme une donnée ; liens `https` seulement, **jamais ouverts par notre serveur** ; aucune donnée de la personne dans les journaux ; audit `backend-security` obligatoire |
| Secret | `JobSearch:Apify:Token` (déjà rangé dans les user-secrets en local) |

## Questions ouvertes

| Question | Recommandation | Réponse du user |
|---|---|---|
| Q1. 2 crédits par recherche ? | Oui : environ 200 FCFA avec le petit pack, moins cher qu'un CV adapté (3 crédits), et rendus si rien n'est trouvé | oui (2026-12-25) |
| Q2. On accepte la source Google par Apify pour les essais ? | Oui pour les essais, avis juridique avant le public | oui (2026-12-25) |
