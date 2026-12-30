# UC-112 à UC-115 : chercher partout, garder ses offres, postuler simplement

**Statut** : écrit le 2026-12-28, en mode light ; règles et maquettes validées par le user le même jour (mélange : postuler comme A, tableau de C, période de B).
**Périmètre critique** : oui (crédits, texte non fiable, liens externes, données envoyées à un fournisseur, paiement).

| N° | Cas d'usage | Crédits |
|---|---|---|
| UC-112 | Chercher des offres dans le monde entier, par ville, période et à distance (revoit UC-096) | 5 pour 10 offres, 10 pour 20 |
| UC-113 | Retrouver toutes ses offres dans un seul tableau, de l'annonce à la réponse (revoit UC-091) | 0 |
| UC-114 | Postuler pas à pas (revoit les écrans de UC-090) | 0 |
| UC-115 | Préparer la recharge dans les pays de Notch Pay (revoit UC-022, UC-023) | 0 |

## Ce qui a été mesuré le 2026-12-28

Dix-huit vraies recherches, moins de 0,30 $ :

| Source (outil Apify) | Ce qu'elle apporte | Limites |
|---|---|---|
| Google (`kaix~google-jobs-scraper`) | les sites locaux : Emploi.cm, MinaJobs, Projobivoire, Apec… | textes coupés à 400 caractères en France ; son filtre « à distance » échoue après 60 secondes |
| LinkedIn (`valig~linkedin-jobs-scraper`) | textes complets, dates exactes, 1 à 10 offres au Cameroun et en Côte d'Ivoire | son filtre « à distance » ne filtre pas |
| JobsPipe (`jobspipe~jobspipe-job-search`) | plus de 60 sites (LinkedIn, Indeed, HelloWork, sites d'entreprises), vrai filtre « à distance », dates exactes | aucune offre au Cameroun ni en Côte d'Ivoire |

Coût : de 0,01 à 0,03 $ pour 10 offres, le double pour 20. **L'offre gratuite d'Apify n'accepte que 5 outils à la fois** : une recherche en utilise 3.

Notch Pay, liste lue sur son API (`GET /channels`, clé de test) : 40 canaux, **2 actifs, MTN et Orange au Cameroun**. Les canaux du Bénin, du Burkina Faso, de la Côte d'Ivoire, du Ghana, du Nigeria, du Sénégal, de la RD Congo, du Kenya, du Rwanda, de la Tanzanie et de l'Ouganda existent mais sont inactifs.

# Partie 1 : métier

## UC-112 Chercher

En tant que candidat, je veux chercher des offres dans le pays, la ville et la période que je choisis, pour ne pas parcourir dix sites. Les règles de UC-096 restent, sauf celles-ci :

| # | Règle | Exemple |
|---|---|---|
| R1 | Le candidat choisit combien d'offres il veut, et le prix est écrit à côté : **10 offres, 5 crédits ; 20 offres, 10 crédits**. | |
| R2 | Il ne paie que ce qui est trouvé : 1 crédit pour 2 offres, arrondi au-dessus. Le reste est rendu et l'écran le dit. Rien trouvé : tout est rendu. Une annonce qu'il a déjà, trouvée par une recherche ou reçue d'une alerte, n'est ni remontrée ni payée deux fois. | 5 offres sur 10 : 3 crédits, 2 rendus |
| R3 | Le pays se choisit dans une liste de **tous les pays** : celui du compte, l'Afrique centrale, l'Afrique de l'Ouest, le reste de l'Afrique, puis le reste du monde. | |
| R4 | La ville n'apparaît qu'une fois le pays choisi : « Toutes les villes », les grandes villes du pays, et un champ libre dessous. | |
| R5 | **À distance** : seulement des offres en télétravail, dans le pays choisi ou « Partout dans le monde ». « Partout » n'existe que pour les offres à distance. | |
| R6 | La période : aujourd'hui, 7 jours, 30 jours, ou des dates précises (un jour, une période, un mois), sur les 2 derniers mois au plus. | du 7 au 28 décembre |
| R7 | Une annonce sans date passe après celles de la période, et le dit : « Date non précisée ». | |
| R8 | Une source en panne n'arrête pas la recherche ; toutes en panne : crédits rendus. | |
| R9 | Une offre à distance réservée à un pays où le candidat n'est pas le dit dans sa raison et descend d'un niveau. | « Réservée aux résidents des États-Unis » |
| R10 | Les recherches et leurs offres sont gardées **60 jours**, puis effacées. | |
| R11 | Seuls partent chez Apify : le métier, la ville, le pays, la langue, la période, « à distance » et le nombre d'offres. | |
| R12 | Les limites de UC-096 R13 se comptent par 10 offres : 300 offres par compte sur 30 jours. Le budget du service aussi. | une recherche de 20 en vaut deux |
| R13 | « Recevoir ces offres chaque jour » ne se propose que pour une recherche sur place dans le pays du compte : les alertes ne cherchent pas ailleurs. | |

## UC-113 Mes offres

En tant que candidat, je veux un seul tableau de toutes mes offres, pour savoir quoi faire ensuite.

| # | Règle |
|---|---|
| R1 | Une ligne par offre : poste, employeur, lieu, date de parution, étape, et **une seule action**. |
| R2 | Les étapes, dans l'ordre : **Nouvelle** (trouvée, collée ou lue, sans CV adapté) : « Postuler » ; **À envoyer** (CV adapté prêt) : « Envoyer » ; **Envoyée** : « Voir », ou « Relancer » après 7 jours sans réponse ; **Réponse** (entretien, refusée, acceptée) : « Préparer » ou « Voir ». |
| R3 | Une nouvelle recherche **ajoute** ses offres. La même annonce trouvée deux fois n'a qu'une ligne. |
| R4 | On filtre par étape, pays, ville, période et « à distance ». Le tableau dit combien d'offres il y a à chaque étape. |
| R5 | Une offre trouvée et jamais ouverte s'efface après 60 jours ; une offre où l'on a postulé reste. |
| R6 | On peut retirer une offre du tableau. |
| R7 | (2026-12-30) Le tableau se lit par pages de 10, 20 ou 50 offres. Changer un filtre ramène à la première page. |
| R8 | (2026-12-30) Ni le tableau, ni les offres trouvées, ni les alertes, ni la fiche ne montrent le site ou le lien d'origine. Exceptions, où l'annonce est indispensable : une annonce trop courte dont il faut copier le texte entier, et une annonce sans adresse où envoyer sa candidature. |

## UC-114 Postuler pas à pas

En tant que candidat qui ne s'y connaît pas, je veux une seule chose à faire par écran. Les règles R1 à R9 de UC-090 restent.

| # | Règle |
|---|---|
| R1 | Quatre étapes, toujours affichées : **CV, Lettre, Message, Envoi**. Le retour ramène à l'étape d'avant, rien n'est perdu. |
| R2 | CV : on relit le CV adapté, « Mon CV est bon » ou « Corriger mon CV ». Sans CV adapté, l'écran propose de l'adapter ou d'envoyer le CV global, comme aujourd'hui. |
| R3 | Lettre : on relit la lettre entière, « Ma lettre est bonne », « Corriger » ou « Ne pas la joindre ». Pas de lettre : l'écrire (prix affiché) ou continuer sans. |
| R4 | Message : e-mail ou WhatsApp, puis le message prêt à relire, « Mon message est bon » ou « Corriger le message ». Sans adresse dans l'annonce, l'écran le dit et ouvre l'annonce. |
| R5 | Envoi : le récapitulatif (fichiers, destinataire) et **trois gestes numérotés** : télécharger les fichiers, ouvrir l'e-mail ou WhatsApp, joindre les fichiers et envoyer. Puis « C'est envoyé ». |

## UC-115 Recharger ailleurs qu'au Cameroun

| # | Règle |
|---|---|
| R1 | Un pays ne propose la recharge que si Notch Pay a **activé** au moins un de ses opérateurs. |
| R2 | La Côte d'Ivoire, le Sénégal, le Bénin et le Burkina Faso sont préparés, **fermés** : opérateurs, francs CFA (XOF) et packs aux prix du Cameroun. |
| R3 | L'admin n'ouvre un moyen de paiement que si Notch Pay le dit actif ; sinon l'écran le dit. Fermer reste toujours possible. |
| R4 | Le Ghana, le Nigeria et la RD Congo attendent : leur monnaie a des décimales, et la façon dont Notch Pay les compte ne se vérifie pas tant que leurs canaux sont inactifs. Le Gabon, le Congo, le Tchad et la Centrafrique n'ont qu'un canal commun, inactif. |

# Partie 2 : technique

## UC-112

- `JobSearchQuery` : `Offers` (10 ou 20), `IsRemote`, `From`, `To` en plus. Anciennes demandes relues avec 10 offres, sur place, sans dates. Le résumé (`Hash`) les contient tous.
- `JobSearchRules.CheckScope(query, today)` : nombre d'offres permis, pays ISO 3166-1, « partout » seulement à distance, période de 60 jours au plus et jamais dans le futur ; sinon `JOB_SEARCH_INVALID`.
- `JobPosting.IsRemote`. `JobPostings.Keep(found, query, today)` : période, puis annonces sans date à la fin, `query.Offers` au plus.
- Sources : trois lecteurs (`JobSources.cs`) sur un même `ApifyClient` ; `ApifyJobSearchProvider` les appelle ensemble et prend une annonce de chacune à tour de rôle. Au plus 4 outils Apify à la fois, les autres attendent.
- Crédits : `offers.search` réserve le prix demandé ; `CompleteAiJobCommand` porte le prix final, `CreditAccount.Debit` rend la différence (mouvement `refund` de la même réservation, crédits achetés rendus d'abord).
- `GET /me/job-searches/options` : `prices` (offres, crédits) remplace `credits`. `POST /me/job-searches` : `countryCode`, `offers`, `isRemote`, `from`, `to`.
- Migration `CvAssistantV9` (R9) seulement : la demande et l'annonce sont en `jsonb`. `KeepFor` : 60 jours ; les limites du mois restent sur 30 jours.
- Texte des annonces : ni caractère invisible, ni moitié de caractère, ni balise ; une seule offre par adresse ; un lien vers le réseau de la personne (IP, `.local`, `.lan`…) est refusé. Une raison de l'assistant qui donne un ordre ou parle d'un moyen de payer absent du CV n'est pas montrée.
- Remboursement par le support (UC-076 R9) : au plus ce que la recherche a vraiment coûté.
- Villes : fichier par pays généré depuis GeoNames (CC BY 4.0), servi en statique.

## UC-113

- Lecture seule `GET /me/offers` (SQL pur) : offres trouvées, offres lues et candidatures réunies par id d'offre, étape déduite, jamais stockée.
- `DELETE /me/offers/{offerId}` pour R6 : l'id est noté dans `hidden_offers` (migration `MyOffers`), rien n'est supprimé.
- Les filtres (R4) se font à l'écran, sur 500 offres au plus, et vivent dans l'adresse.
- Les pages (R7) aussi : `?page=` et `?size=`, `useOfferPages` et `paginate`. L'API donne toujours `url` et `source`, que le front ne lit plus (R8).

## UC-114

Front seulement. Étape dans l'adresse (`?step=`), écran de parcours à finir (`components/focus-shell`).

## UC-115

- `PaymentMethod` : `moov_money`, `wave` et `free_money` en plus. `NotchPayPaymentProvider` choisit le canal par pays et par moyen.
- `IPaymentProvider.IsActivated(pays, moyen)` lit `GET /channels`. `SetPaymentMethodOpen` (`ICommandInSteps`) l'interroge hors transaction, puis envoie `SavePaymentMethodOpen`, qui écrit et note le geste au journal ; refus `PAYMENT_METHOD_NOT_ACTIVATED` (422).
- Migration `PreparedCfaCountries`. Ouvrir un pays : `docs/mise-en-service.md`, « Autres pays ».
