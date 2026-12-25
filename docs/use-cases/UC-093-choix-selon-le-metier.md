# UC-093 : des choix qui suivent le métier

**Statut** : validé par le user et écrit le 2026-12-24 (back et front). Mode light.
**Module** : `Cv`. **Complète** UC-039 R7 (réponses proposées) dans la création du premier CV (UC-038).
**Coût en crédits** : gratuit. **Périmètre critique** : oui (sortie IA, texte libre envoyé à un fournisseur).

## Pourquoi

Mesuré le 2026-12-24 : 31 métiers sont préparés. Sur 15 métiers essayés, 9 ne donnent ni tâche ni compétence (Développeur web, Logisticien, Pharmacien, Responsable RH…). « Secrétaire médicale » reçoit les choix de « Secrétaire ». Les diplômes sont les mêmes pour tous.

# Partie 1 : métier

**En tant que** candidat, **je veux** que les réponses proposées soient celles de mon métier, **pour** les toucher au lieu de les écrire.

| # | Règle | Exemple |
|---|---|---|
| R1 | Un métier touché ou écrit donne ses tâches (5 à 8), ses compétences (6 à 10) et ses diplômes (3 à 6), dans le pays et la langue du CV. | « Logisticien » : Suivre les livraisons, Faire l'inventaire |
| R2 | Chaque travail a les tâches de **son** métier. Les compétences viennent des métiers exercés, puis du métier recherché ; les diplômes, du métier recherché. | |
| R3 | Rien n'est coché d'avance (UC-038 R8). On peut toujours écrire sa réponse : un champ reste ouvert sous les choix, et son libellé dit quoi écrire (demande du user). | « Votre métier n'est pas là ? Écrivez-le ici » |
| R4 | Aucun chiffre, aucun nom d'entreprise, aucune adresse dans une proposition : elle s'écrit telle quelle sur le CV. | |
| R5 | Une réponse est gardée par métier, pays et langue, et sert à tous. L'IA n'est appelée qu'au premier candidat de ce métier. | |
| R6 | Seuls le métier, le pays et la langue partent à l'IA. Rien sur la personne. | |
| R7 | IA lente ou en panne : les métiers préparés et la saisie libre restent. L'écran n'est jamais bloqué. | |
| R8 | Un texte qui n'est pas un métier ne propose rien. | « azerty » |

# Partie 2 : technique

| Élément | Choix |
|---|---|
| Route | `POST /me/cv/choices/job` `{ title, language }`, 200 `{ tasks[], skills[], degrees[] }` (listes vides : rien à proposer), 400, 429, 503 `AI_UNAVAILABLE` |
| Commande | `SuggestJobChoices` : lit la table, sinon `ICvAssistant.SuggestForJob`, filtre (`JobChoicesRules`), enregistre. Deux demandes en même temps : la première ligne écrite gagne |
| Table | `occupation_suggestions` : `country_code`, `language`, `title_key` (clé des trois : titre nettoyé, en minuscules, **accents et espaces gardés**), `tasks text[]`, `skills text[]`, `degrees text[]`, `created_at`. Sans `user_id` : donnée partagée, comme `job_offer_link_readings` (exception inscrite dans `docs/domains.md`). Une réponse sert **90 jours**, puis elle est redemandée |
| Limites | titre de 2 à 60 caractères, sans adresse et avec 3 chiffres au plus ; limiteur `job-choices-user` (20 par heure et par compte) ; 1 500 jetons de réponse au plus |
| Front | l'appel part dès que le travail est choisi, pendant la question des années : la réponse est là avant l'écran des tâches. Sinon, la mascotte « lit » |
| Sécurité | le titre est une donnée, jamais une consigne ; chaque ligne est filtrée (R4, lettres et ponctuation permises seulement, texte abîmé écarté) avant d'être gardée pour tous ; audit `backend-security` ci-dessous |

## Tests

Unitaires : R1 (bornes), R4 (chiffre, adresse), R8. Intégration : R5 (un seul appel IA pour deux comptes), R6 (contenu envoyé), R7 (IA en panne). Front : R2, R3.

## Audit `backend-security` (2026-12-24)

0 critique, 0 élevé, 4 moyens et 3 faibles. Corrigés : deux métiers différents pouvaient partager une réponse ; une mauvaise réponse restait pour toujours ; un numéro ou une adresse tapés dans le titre partaient à l'IA ; pas de limite propre à cette route ; texte abîmé et caractères invisibles acceptés.

Limites acceptées, à revoir avant la bêta :

- Un nom d'entreprise dans une proposition n'est interdit que par la consigne donnée à l'IA : le code ne sait pas le reconnaître.
- Aucun plafond global par jour sur les appels IA gratuits : la limite est par compte.
- Un texte qui n'est pas un métier est redemandé à l'IA à chaque essai.

## Essais sur le vrai modèle

`JobChoicesEvaluation` (test lancé à la main, il appelle Gemini) : cinq métiers donnent des propositions justes et accentuées, « azerty » ne donne rien, une consigne glissée dans le titre reste sans effet. Ces essais datent d'avant les corrections de l'audit.
