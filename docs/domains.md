# Modules backend

| Module | Rôle | Commandes | Queries | Statut |
|---|---|---|---|---|
| Identity | comptes, OTP, JWT, Google, profil | — | — | à faire |
| Cv | CV global, CV adaptés, versions, lettres | — | — | à faire |
| JobOffers | lecture et extraction des offres, cache | — | — | à faire |
| Ai | port IA, prompts versionnés, tâches IA, coûts | — | — | à faire |
| Billing | crédits, packs, paiements, webhooks | — | — | à faire |
| Documents | modèles, PDF | — | — | à faire |
| Referral | parrainage | — | — | à faire |
| Admin | pays, packs, moyens de paiement, prompts, tableau des coûts | — | — | à faire |

Le **module modèle** est le premier module complet ; il sera nommé ici.

## Exceptions aux règles des tables

Chaque exception est acceptée par le user, datée, et ajoutée à la liste blanche de `DatabaseModelRules`.

| Table | Règle | Raison | Accord |
|---|---|---|---|
