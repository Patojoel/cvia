# UC-105 et UC-106 : parrainage

**Statut** : terminé le 2026-12-25 (back et front, mode light). Source : PRD PAY-04 et écran E19. Le user a demandé de prendre les options recommandées jusqu'à la fin du MVP.

| UC | En tant que | Je veux |
|---|---|---|
| UC-105 | candidat | un code à moi et un bouton pour le partager par WhatsApp |
| UC-106 | candidat et filleul | recevoir chacun 5 crédits après la première recharge du filleul |

## Règles

| # | Règle | Exemple |
|---|---|---|
| R1 | Chaque compte reçoit un code de 8 caractères, sans I, L, O, 0 ni 1. | `K7PQ2MXA` |
| R2 | Le code se donne à l'inscription seulement, par le lien partagé (`?ref=`) ; un code inconnu n'empêche pas de s'inscrire. | un compte déjà ouvert ne peut pas devenir filleul |
| R3 | La première recharge **confirmée** du filleul donne 5 crédits à chacun. S'inscrire ne donne rien au parrain. | Awa parraine Paul ; Paul recharge : Awa 5, Paul 5 |
| R4 | Les crédits du parrainage sont offerts : ils expirent comme ceux de bienvenue et se dépensent en premier. | |
| R5 | Le parrain est payé pour 20 filleuls au plus par période de 30 jours ; le filleul reçoit toujours les siens. | le 21e filleul reçoit 5, le parrain 0 |
| R6 | Personne ne se parraine soi-même, et un filleul n'a qu'un parrain. | |
| R7 | L'écran ne dit jamais qui est le filleul : seulement la date d'inscription et si les crédits sont arrivés. | |

Coût : 5 + 5 crédits offerts par nouveau client payant. Aucun paiement en argent.

## Technique

- Module `Referrals` : tables `referral_codes`, `referrals`, `referral_rewards` (migration `Referrals`, qui donne un code aux comptes déjà ouverts).
- Événements : `identity.user_registered` donne le code et relie le filleul ; `billing.payment_confirmed` décide la récompense ; `referral.rewarded` crédite les deux comptes (`Billing`, mouvement `referral_bonus`). Chaque abonné a sa transaction et ne passe qu'une fois.
- `GET /api/v1/me/referral` : `{ code, creditsEach, earnedCredits, referredCount, referred: [{ joinedAt, rewardedAt, earnedCredits }] }`. `code` est `null` pendant les quelques secondes qui suivent l'inscription.

### Limites connues

- Risque accepté : une personne qui a deux numéros peut se parrainer avec le second. Elle gagne au plus 100 crédits par période de 30 jours, et doit acheter un pack à chaque fois. À revoir si le suivi montre un abus (comparer le numéro qui paie).
- Deux recharges de filleuls traitées au même instant peuvent dépasser le plafond d'un filleul.
- Un compte purgé puis recréé avec la même carte SIM peut redevenir filleul (le numéro n'est plus connu après la purge).
- Si le lien au parrain est traité après la première recharge (panne de plus de quelques minutes), la récompense est perdue.

## Front (E19)

- Route `/app/referral`, module `modules/candidate/referral`. Entrées : une ligne dans le profil et une carte dans l'écran des crédits (« Parrainer : 5 crédits pour vous, 5 pour votre filleul »).
- Le code en grand, avec « Copier », et l'action principale « Partager sur WhatsApp » (`https://wa.me/?text=…`, texte écrit par react-intl, lien de l'application avec `?ref=<code>`). Partage natif en second choix quand l'appareil le propose.
- La règle en une phrase, puis « Vos filleuls » : date d'inscription, « 5 crédits reçus » ou « En attente de sa première recharge » ; total reçu en haut.
- État vide : personne encore, avec l'action de partage. Code pas encore prêt : la mascotte et « On prépare votre code », relecture après quelques secondes.
- La capture du code à l'inscription existe déjà (`cv-ia:referral-code`) : la relire et vérifier que le lien partagé l'alimente.
