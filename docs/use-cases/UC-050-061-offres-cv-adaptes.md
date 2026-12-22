# UC-050 à UC-061 Offres d'emploi et CV adaptés (étape 1)

À valider par le user (partie métier et maquettes). Mode light, sans agents. PRD : OFF-01 à OFF-05, CVA-01, CVA-03, CVA-05, EXP-02, E09 à E12, E15, §5, R2 à R8, R12, §8 (pipeline d'un CV adapté).

## Découpage

| N° | Cas d'usage | PRD | Écran | Crédits |
|---|---|---|---|---|
| UC-050 | Coller le texte d'une offre | OFF-03 | E09 | 0 |
| UC-051 | Envoyer une capture ou une photo de l'offre | OFF-02 | E09 | 0 |
| UC-052 | Coller le lien d'une offre | OFF-01, R12 | E09 | 0 |
| UC-053 | Vérifier et corriger la fiche de l'offre | OFF-04 | E10 | 0 |
| UC-054 | Voir son score de correspondance avant de payer | OFF-05 | E10 | 0 |
| UC-060 | Générer un CV adapté à une offre, avec le score avant et après | CVA-01, CVA-03 | E11, E12 | 3 |
| UC-061 | Voir et gérer ses CV adaptés (renommer, dupliquer, supprimer) | CVA-05 | E15 | 0 |

Étapes suivantes (fiches à écrire après celle-ci) : UC-062 lettre de motivation (CVA-04, 2 crédits, 4 avec le CV), UC-063 CV depuis une offre sans CV global (CVA-02, 4 crédits), UC-064 modifier un CV adapté à la main et par l'IA (EDIT-01, EDIT-02), UC-065 versions et retour arrière (EDIT-03), UC-066 remonter une info au CV global (EDIT-04), UC-067 mettre à jour ses CV adaptés depuis le CV global (EDIT-05).

## Partie 1 : métier

### UC-050 à UC-052 Ajouter une offre

**En tant que** candidat, **je veux** donner une offre par son texte, une capture ou son lien **pour** que l'application la lise à ma place.

| # | Règle | Exemple |
|---|---|---|
| R1 | Trois manières, en onglets sur E09 : Lien, Capture, Texte. L'onglet ouvert par défaut est Lien. | |
| R2 | Texte : 15 000 caractères au plus, 100 au moins. | Une annonce copiée depuis WhatsApp. |
| R3 | Capture : JPG, PNG ou WEBP, 10 Mo au plus, une seule image ; lue par l'IA vision. | Affiche Facebook. |
| R4 | Lien : page publique en http ou https ; lecture en moins de 15 s ; les PDF liés sont lus. Échec : « On n'a pas pu lire cette page. Envoie une capture ou colle le texte », avec les deux boutons. On ne contourne aucune protection (LinkedIn). | |
| R5 | Un lien déjà lu (même adresse, normalisée) réutilise la lecture existante, pour tous les candidats (R12) : instantané. | Deux candidats collent la même offre de l'ONG. |
| R6 | Lire une offre est gratuit, mais limité (anti-abus) : 20 offres par jour et par compte. | 21e offre du jour : « Reviens demain ». |
| R7 | La lecture se fait en tâche de fond avec la progression (lecture, extraction) ; le candidat peut quitter et revenir. | |
| R8 | Ce qui n'est pas une offre d'emploi (menu de restaurant, page vide) est refusé : `NOT_A_JOB_OFFER`, « Ce texte ne ressemble pas à une offre ». | |
| R9 | Les fichiers et le texte brut d'une offre sont effacés après 90 jours ; la fiche extraite et les CV adaptés restent. | |

### UC-053 Vérifier la fiche de l'offre

| # | Règle |
|---|---|
| R1 | La fiche montre : poste, entreprise, lieu, type de contrat, missions, compétences demandées, diplôme, expérience, langue, date limite. Un champ non trouvé reste vide, jamais inventé. |
| R2 | Chaque champ se corrige, gratuitement. La correction ne vaut que pour le candidat (la lecture partagée du lien n'est pas modifiée). |
| R3 | Date limite passée : bandeau discret « La date limite est passée », sans blocage. |
| R4 | Langue de l'offre détectée (FR ou EN) : c'est la langue du futur CV adapté par défaut. |

### UC-054 Score de correspondance

| # | Règle | Exemple |
|---|---|---|
| R1 | Gratuit, calculé dès que la fiche est prête : score sur 100, compétences présentes (dans le CV global) et manquantes. | 62/100 ; présentes : Excel, comptabilité ; manquantes : SAP. |
| R2 | Recalculé après une correction de la fiche ou un changement du CV global. | |
| R3 | Sans CV global : pas de score, l'écran propose de créer le CV global (UC-063 viendra plus tard). | |
| R4 | Pour une compétence manquante, l'IA dit comment valoriser l'existant, sans l'inventer (R6 du PRD). | « Tu n'as pas SAP, mais tu as utilisé Sage : mets-le en avant. » |

### UC-060 Générer un CV adapté

**En tant que** candidat, **je veux** un CV adapté à une offre **pour** avoir plus de réponses.

| # | Règle | Exemple |
|---|---|---|
| R1 | Coût : 3 crédits, affichés sur le bouton « Générer mon CV · 3 crédits ». Réservés, débités au succès, rendus en cas d'échec (R8). | |
| R2 | Le CV adapté est une copie complète et indépendante du CV global, liée à l'offre et à la version du CV global d'origine (R2). Le CV global ne change jamais (CVG-06, R3). | |
| R3 | L'IA sélectionne, réordonne et reformule selon l'offre, sans rien inventer (R5) : chaque employeur, diplôme, date et compétence du CV adapté existe dans le CV global. Contrôle automatique ; une sortie qui ajoute est refusée, nouvelle tentative, puis remboursement. | |
| R4 | Langue du CV = langue de l'offre par défaut (CVA-01) ; avant de générer, le candidat peut garder la langue de son CV global. | Offre en anglais, CV global en français : CV adapté en anglais, sauf choix contraire. |
| R5 | Durée : moins de 30 s ; écran E11 avec les étapes (lecture, sélection, rédaction) ; annulable avant la fin (crédits rendus). | |
| R6 | Le résultat (E12) montre l'aperçu, le score avant et après, et les écarts restants (CVA-03). | 62 → 84 ; reste : SAP. |
| R7 | Mise en page, style (UC-048) et format du CV global sont repris ; ils se changent ensuite gratuitement pour ce CV. | |
| R8 | Le PDF et le Word d'un CV adapté payé se téléchargent sans limite et gratuitement (EXP-02). | |
| R9 | Titre par défaut : « Poste · Entreprise ». | « Comptable · Sotrac » |
| R10 | Générer deux fois pour la même offre est permis (deuxième paiement), avec un avertissement « Tu as déjà un CV pour cette offre ». | |

### UC-061 Gérer ses CV adaptés

| # | Règle |
|---|---|
| R1 | Mes CV (E15) : une carte par CV adapté, avec le titre, l'entreprise, le score après, la date ; les plus récents en haut. |
| R2 | Renommer (60 caractères), dupliquer (gratuit, copie indépendante), supprimer (confirmation, définitif, pas de remboursement). |
| R3 | Vide : illustration et « Adapter mon CV à une offre ». Sans CV global : « Crée d'abord ton CV global ». |

### Refus communs

| Cas | Code |
|---|---|
| Offre d'un autre compte | `JOB_OFFER_NOT_FOUND` (404, jamais 403) |
| Lien non lisible | `JOB_OFFER_LINK_UNREADABLE` |
| Adresse interdite (réseau privé, autre protocole) | `JOB_OFFER_LINK_INVALID` |
| Pas une offre | `NOT_A_JOB_OFFER` |
| Trop d'offres aujourd'hui | `JOB_OFFER_DAILY_LIMIT` |
| Pas de CV global | `GLOBAL_CV_NOT_FOUND` |
| Solde insuffisant | `INSUFFICIENT_CREDITS` |

### Questions ouvertes

| # | Question | Proposition |
|---|---|---|
| Q1 | Limite de 20 offres par jour et par compte ? | Oui |
| Q2 | Un CV adapté dans une autre langue que le CV global, c'est une traduction (V2 dans le PRD) au prix normal de 3 crédits ? | Oui, au prix normal : c'est la règle CVA-01 |
| Q3 | Générer deux fois pour la même offre se paie deux fois ? | Oui, avec l'avertissement |
| Q4 | Annuler une génération en cours rend les crédits ? | Oui |
| Q5 | Le style et le modèle d'un CV adapté se règlent à part du CV global ? | Oui, copiés à la création puis indépendants |

## Partie 2 : technique

À écrire après la validation de la partie métier et des maquettes (SSRF sur la lecture des liens : périmètre critique, `backend-security` obligatoire).
