# UC-070 à UC-086 : Administration (phase 3, bêta Cameroun)

**Statut** : terminé le 2026-12-25 (back et front, mode light). Partie métier validée par le user le 2026-12-23, avec les 18 questions et les écrans A01 à A10 (toile « CV IA : maquettes du module CV », étape 8). Décisions sur les écrans : admin sur téléphone (onglets Accueil, Comptes, Coûts, Journal, Menu) et sur ordinateur (barre latérale) ; recherche de compte en premier à l'accueil ; simple confirmation pour fermer le dernier moyen de paiement ou retirer le dernier pack ; journal filtré par action seulement ; indicateurs filtrés par langue de l'interface du candidat. Conception confiée à `backend-architecture`.
**Module** : `Admin` (lit et écrit par les commandes et queries publiques d'`Identity`, `Billing`, `Ai`, `Cv`, `JobOffers`)
**Exigence PRD** : §10 « Administration (rôle admin) : gestion des pays, packs, moyens de paiement, modèles, prompts IA versionnés, tableau de bord des coûts et remboursements manuels » ; §6 (paramétrage par pays) ; §7 (coût IA enregistré par action, réconciliation) ; §8 (« l'API contrôle les crédits et enregistre les coûts ») ; §9 (`AiJobs` : Model, TokensIn, TokensOut, CostUsd ; grand livre immuable) ; §12 phase 3 (« réglage des prix, suivi des coûts IA et des indicateurs ») ; §13 (indicateurs) ; §14 (coût IA, support WhatsApp)
**Coût en crédits** : 0 pour toutes les actions d'administration.
**Périmètre critique** : oui, entièrement (autorisation et rôle admin, crédits et prix, données personnelles, journaux, prompts IA).

Le PRD ne décrit aucun écran d'administration (E01 à E20 sont des écrans candidat). Les écrans de l'espace admin (A01…) sont à maquetter et à faire valider avant le code.

## Découpage

| N° | Cas d'usage | Dépend de | PRD | Écran |
|---|---|---|---|---|
| UC-070 | Accorder le rôle admin à un compte (exploitant, hors application) | Identity | §10 | aucun |
| UC-071 | Retirer le rôle admin à un compte (exploitant, hors application) | UC-070 | §10 | aucun |
| UC-072 | Ouvrir l'espace d'administration | UC-070 | §10 | A01 |
| UC-073 | Inscrire chaque action d'administration au journal (mécanisme, sans écran) | UC-072 | §7 (sécurité), §9 (immuable) `[HYPOTHÈSE]` | aucun |
| UC-074 | Retrouver un compte par son numéro ou son e-mail | UC-072, UC-073 | §14 (support) | A02 |
| UC-075 | Voir la fiche de support d'un compte | UC-074 | §14 (support) | A03 |
| UC-076 | Corriger le solde d'un compte (ligne au grand livre) | UC-075 | §10 (remboursements manuels), §9 | A03 |
| UC-077 | Créer un pack de crédits pour un pays | UC-073 | §6, §10, R11 | A04 |
| UC-078 | Modifier un pack (prix, crédits, ordre, mise en avant) | UC-077 | §6, §12, R11 | A04 |
| UC-079 | Retirer un pack de la vente, ou l'y remettre | UC-077 | §9 (`IsActive`) | A04 |
| UC-080 | Ouvrir ou fermer un moyen de paiement dans un pays | UC-073 | §6, §9 (`IsActive`) | A05 |
| UC-081 | Modifier les réglages d'un pays (crédits de bienvenue, langue par défaut) | UC-073 | §6, §9 | A06 |
| UC-082 | Enregistrer le coût de chaque appel IA (mécanisme, sans écran) | Ai | §7, §8, §9 | aucun |
| UC-083 | Voir le tableau des coûts IA | UC-082 | §10, §12, §13 | A07 |
| UC-084 | Choisir la version active d'un prompt | UC-082 | §8, §10 | A08 |
| UC-085 | Voir les indicateurs de la bêta | UC-082 | §12, §13 | A09 |
| UC-086 | Consulter le journal des actions d'administration | UC-073 | `[HYPOTHÈSE]` | A10 |

**Reporté (pas nécessaire à la bêta Cameroun)** :

- Ajouter un pays, l'ouvrir aux inscriptions ou le fermer (§6) : avant la vague 2. Le Cameroun existe par le seed.
- Proposer ou retirer des modèles de mise en page par pays (§10 « modèles ») : les 4 modèles sont ouverts au Cameroun ; avant la vague 2.
- Ajouter un opérateur ou changer le fournisseur qui encaisse un moyen de paiement : avec le choix de l'agrégateur réel (PRD §14, UC-023 Q1).
- Écrire une nouvelle version de prompt depuis l'admin : voir Q12.
- Réconciliation quotidienne avec le relevé du fournisseur (§7) : avec l'agrégateur réel ; la relance des paiements en attente existe déjà (UC-023).
- Rendre de l'argent Mobile Money depuis l'admin : voir Q4.
- Suspendre un compte (fraude) : absent du PRD, voir Q17.
- Rôles admin séparés (support, finance) : voir Q3.

---

# Partie 1 : métier (`usecase-writer`)

## Règles communes à tout l'espace admin

| # | Règle (refus d'abord) | Exemple | Source |
|---|---|---|---|
| RC1 | Toute action ou lecture d'administration est refusée à un compte sans rôle admin, comme si elle n'existait pas. | Un candidat qui devine l'adresse de l'espace admin : « page introuvable ». | §10 ; CLAUDE.md (autorisation) |
| RC2 | Le rôle est vérifié à **chaque** demande, pas seulement à la connexion : un rôle retiré ou un compte supprimé perd l'accès tout de suite. | Rôle retiré à 10 h 00 : la demande de 10 h 01 est refusée, même avec la session ouverte. | `[HYPOTHÈSE]`, comme UC-010 R4 |
| RC3 | Toute modification faite par un admin est inscrite au journal (UC-073), dans le même tout-ou-rien que la modification. | Le prix change : le journal a la ligne ; si l'écriture échoue, ni l'un ni l'autre. | `[HYPOTHÈSE]` |
| RC4 | Une modification renvoyée (réseau coupé) ne s'applique qu'une fois. | Correction de +3 crédits envoyée deux fois : +3, une seule ligne. | §7 (requêtes idempotentes) |
| RC5 | Deux admins qui modifient le même objet en même temps : la seconde modification est refusée (« modifié entre-temps, rechargez »), rien n'est écrasé. | Deux admins changent le prix du pack Standard. | backend/CLAUDE.md (concurrence optimiste) |
| RC6 | Rien de ce qui varie par pays n'est saisi dans le code : prix, devise, packs, moyens de paiement, crédits de bienvenue se règlent par l'admin. | | §6 |
| RC7 | Le coût en crédits des actions (tableau du PRD §5) n'est **pas** réglable dans l'admin. | | R11 ; Q18 |
| RC8 | L'espace admin est en FR et en EN selon la langue du compte de l'admin ; aucun texte en dur. | | §6 ; CLAUDE.md |

---

## UC-070 Accorder le rôle admin

**En tant qu'** exploitant de la plateforme, **je veux** accorder le rôle admin à un compte existant, **pour** qu'une personne de l'équipe administre la bêta.

- **Avant** : le compte existe, n'est pas en cours de suppression.
- **Après** : le compte a le rôle admin ; c'est inscrit au journal (qui, quand, quel compte).
- **Refus** : rien ne change.

| # | Règle | Exemple | Source |
|---|---|---|---|
| R1 | Aucune route publique, aucun écran ne permet de devenir admin : seul l'exploitant, hors de l'application, accorde le rôle. | Aucun bouton « devenir admin » n'existe. | demande du user ; Q1 |
| R2 | Le compte doit avoir un numéro vérifié. | Compte Google sans numéro : refusé. | `[HYPOTHÈSE]` ; Q2 |
| R3 | Un compte en cours de suppression ou inconnu est refusé. | | UC-010 |
| R4 | Accorder le rôle à un compte déjà admin ne change rien et ne duplique rien. | | RC4 |

- S1 (R1) : Étant donné un compte au numéro vérifié, Quand l'exploitant lui accorde le rôle, Alors le compte ouvre l'espace admin à sa demande suivante et le journal a une ligne « rôle accordé ».
- S2 (R1) : Étant donné un candidat connecté, Quand il cherche à s'accorder le rôle par l'application, Alors aucun moyen n'existe (refus RC1).
- S3 (R2) : Étant donné un compte Google sans numéro, Quand l'exploitant lui accorde le rôle, Alors c'est refusé et rien ne change.
- S4 (R3) : Étant donné un compte en cours de suppression, Quand l'exploitant lui accorde le rôle, Alors c'est refusé.
- S5 (R4) : Étant donné un compte déjà admin, Quand l'exploitant lui accorde à nouveau le rôle, Alors rien ne change et le journal n'a pas de seconde ligne.

## UC-071 Retirer le rôle admin

**En tant qu'** exploitant, **je veux** retirer le rôle admin, **pour** couper l'accès d'une personne qui quitte l'équipe.

| # | Règle | Exemple | Source |
|---|---|---|---|
| R1 | Comme UC-070 R1 : seul l'exploitant, hors application. | | Q1 |
| R2 | L'effet est immédiat (RC2) ; le compte reste un compte candidat normal, avec ses CV et ses crédits. | | `[HYPOTHÈSE]` |
| R3 | Retirer le rôle d'un compte qui ne l'a pas ne change rien. | | RC4 |
| R4 | La suppression d'un compte admin (UC-010) lui retire l'accès dès la demande (RC2). | | UC-010 R4 |

- S1 (R1, R2) : Étant donné un admin avec l'espace ouvert, Quand l'exploitant retire son rôle, Alors sa demande suivante est refusée, et son onglet Crédits reste accessible.
- S2 (R3) : Étant donné un compte sans rôle, Quand l'exploitant retire le rôle, Alors rien ne change.
- S3 (R4) : Étant donné un admin qui demande la suppression de son compte, Quand il ouvre ensuite l'espace admin, Alors c'est refusé.

## UC-072 Ouvrir l'espace d'administration

**En tant qu'** admin, **je veux** ouvrir l'espace d'administration, **pour** accéder aux outils de la bêta.

| # | Règle | Exemple | Source |
|---|---|---|---|
| R1 | L'admin se connecte comme tout le monde (code OTP ou Google) ; l'espace admin n'est proposé qu'aux comptes qui ont le rôle. | Un candidat ne voit aucune entrée « Administration ». | §10 ; Q2 |
| R2 | Un compte sans rôle qui ouvre l'adresse de l'espace voit « page introuvable » (RC1). | | RC1 |
| R3 | Un admin passe de l'espace candidat à l'espace admin sans se reconnecter. | | `[HYPOTHÈSE]` |
| R4 | L'accueil de l'espace admin montre les entrées : comptes, packs, moyens de paiement, pays, coûts IA, prompts, indicateurs, journal. | | §10 |

- S1 (R1, R4) : Étant donné un admin connecté, Quand il ouvre l'espace admin, Alors il voit les entrées de R4.
- S2 (R2) : Étant donné un candidat connecté, Quand il ouvre l'adresse de l'espace admin, Alors il voit « page introuvable ».
- S3 (R2) : Étant donné un visiteur non connecté, Quand il ouvre l'adresse, Alors il est envoyé vers la connexion, puis « page introuvable » s'il n'est pas admin.

## UC-073 Inscrire chaque action d'administration au journal (mécanisme)

**En tant que** responsable de la plateforme, **je veux** que chaque action d'un admin laisse une trace, **pour** savoir qui a changé quoi, et quand.

| # | Règle | Exemple | Source |
|---|---|---|---|
| R1 | Chaque modification (UC-070, UC-071, UC-076 à UC-081, UC-084) inscrit : l'admin (ou « exploitant »), la date, l'action, l'objet, la valeur avant, la valeur après, le motif s'il y en a un. | « Pack Standard CM : prix 2 500 → 3 000 FCFA, par admin X, le 2027-01-10 à 14 h 02. » | `[HYPOTHÈSE]` |
| R2 | Le journal ne se modifie ni ne s'efface, même par un admin. | | `[HYPOTHÈSE]`, comme le grand livre (§9) |
| R3 | Le journal ne contient ni code OTP, ni jeton, ni numéro en clair : le compte concerné est désigné par son identifiant. | | CLAUDE.md (logs, données personnelles) |
| R4 | Si Q8 est acceptée : l'ouverture d'une fiche de support (UC-075) est aussi inscrite. | | Q8 |
| R5 | À la purge d'un compte (UC-011), les lignes qui le concernent restent, sans donnée personnelle. | | `[HYPOTHÈSE]` ; Q8 |

- S1 (R1) : Étant donné un pack à 2 500 FCFA, Quand un admin le passe à 3 000, Alors le journal a une ligne avec avant 2 500, après 3 000, l'admin et la date.
- S2 (RC3) : Étant donné une modification refusée (prix nul), Quand l'admin l'envoie, Alors le journal n'a aucune ligne.
- S3 (R2) : Étant donné une ligne du journal, Quand un admin cherche à la modifier, Alors aucun moyen n'existe.

## UC-074 Retrouver un compte

**En tant qu'** admin (support), **je veux** retrouver un compte par son numéro ou son e-mail, **pour** répondre à un candidat qui écrit au support WhatsApp.

| # | Règle | Exemple | Source |
|---|---|---|---|
| R1 | Recherche par numéro complet (format international), par e-mail complet, ou par identifiant de compte. Pas de recherche partielle ni de liste de tous les comptes. | « +237 6 99 00 00 00 » ou « 699000000 » avec le Cameroun : trouvé. « 699 » : refusé, « numéro incomplet ». | `[HYPOTHÈSE]` ; données minimales (§14) |
| R2 | Aucun résultat : « Aucun compte ». Un compte effacé (UC-011) n'existe plus. | | UC-011 |
| R3 | Un compte en cours de suppression est trouvé, marqué « suppression demandée le … ». | | UC-010 |

- S1 (R1) : Étant donné un compte au numéro +237699000000, Quand l'admin cherche « 699000000 » avec le Cameroun, Alors il voit ce compte.
- S2 (R1) : Quand l'admin cherche « 699 », Alors c'est refusé (« numéro incomplet »).
- S3 (R2) : Étant donné un compte effacé depuis UC-011, Quand l'admin cherche son numéro, Alors « Aucun compte ».
- S4 (R3) : Étant donné un compte en cours de suppression, Quand l'admin le cherche, Alors il le voit avec la mention.

## UC-075 Voir la fiche de support d'un compte

**En tant qu'** admin, **je veux** voir l'état d'un compte, **pour** comprendre le problème d'un candidat (paiement, crédits, tâche IA échouée).

| # | Règle | Exemple | Source |
|---|---|---|---|
| R1 | La fiche montre : date d'inscription, pays, langue, moyens de connexion (numéro vérifié, Google, e-mail vérifié), état (actif, suppression demandée), rôle admin, solde (dont offerts et leur échéance), les mouvements de crédits, les paiements (date, pack, montant, opérateur, référence du fournisseur, statut), les tâches IA (date, genre, statut, raison de l'échec, crédits réservés, débités ou rendus). | Paiement « expiré » à 14 h 02 puis confirmé à 14 h 14 : visible avec les 30 crédits. | §14 (support) ; `[HYPOTHÈSE]` sur la liste |
| R2 | La fiche ne montre pas le contenu des CV, lettres, offres, photos ni le numéro payeur. | | §7 (données minimales) ; Q7 |
| R3 | Lecture seule : rien ne change sur le compte. | | |

- S1 (R1) : Étant donné un compte avec 35 crédits dont 5 offerts et un paiement confirmé, Quand l'admin ouvre sa fiche, Alors il voit le solde 35, dont 5 offerts et leur échéance, et le paiement confirmé avec sa référence.
- S2 (R1) : Étant donné une tâche « CV adapté » échouée et remboursée, Quand l'admin ouvre la fiche, Alors il voit l'échec, sa raison et la ligne de remboursement.
- S3 (R2) : Étant donné un compte avec un CV global, Quand l'admin ouvre la fiche, Alors aucun contenu du CV n'apparaît.

## UC-076 Corriger le solde d'un compte

**En tant qu'** admin, **je veux** ajouter ou retirer des crédits à un compte, avec un motif, **pour** réparer une erreur (tâche ratée non rendue, paiement encaissé non crédité, geste commercial).

- **Avant** : le compte existe, n'est pas en cours de suppression.
- **Après** : une **nouvelle ligne** au grand livre, signée, avec le motif ; le solde change ; une ligne au journal. Aucune ligne existante n'est modifiée.
- **Refus** : rien n'est écrit, le solde reste le même.

| # | Règle | Exemple | Source |
|---|---|---|---|
| R1 | Une correction est toujours une nouvelle ligne au grand livre, jamais la modification ou la suppression d'une ligne. | Erreur de +30 : on ajoute une ligne de -30, la première reste. | §9 (grand livre immuable) |
| R2 | Le motif est obligatoire, choisi dans une liste (remboursement d'une tâche, paiement encaissé non crédité, geste commercial, retrait d'une erreur), avec un commentaire de 10 à 500 caractères. | Commentaire « ok » : refusé. | `[HYPOTHÈSE]` ; Q5 |
| R3 | Un retrait ne rend jamais le solde négatif ; il ne touche pas aux crédits réservés par une tâche en cours. | Solde 2 disponibles, 3 réservés, retrait de 3 : refusé. Retrait de 2 : accepté, solde 0. | R9 |
| R4 | Montant entier, non nul, de 1 à 100 crédits par correction. | 100 : accepté ; 101 : refusé ; 0 : refusé. | `[HYPOTHÈSE]` ; Q6 |
| R5 | Les crédits ajoutés n'expirent pas, sauf « geste commercial », qui expire comme des crédits offerts (90 jours). | Geste commercial de 5 : visible « dont 5 offerts, jusqu'au … ». | R10 ; Q5 |
| R6 | Un admin ne corrige pas son propre solde. | | `[HYPOTHÈSE]` ; Q6 |
| R7 | Un compte en cours de suppression est refusé. | | UC-010 |
| R8 | Le candidat voit la ligne dans son historique : « Correction par le support » et le montant, jamais le commentaire interne. | | PAY-02 ; `[HYPOTHÈSE]` |
| R9 | « Remboursement d'une tâche » et « paiement encaissé non crédité » désignent la tâche ou le paiement réparé : la correction ajoute au plus ses crédits, et une même cause ne se corrige qu'une fois. Les deux autres motifs n'en désignent pas. | Tâche débitée de 3 crédits : 4 est refusé, 3 est accepté, une seconde fois est refusée. | audit du 2026-12-25 |
| R10 | Un admin ajoute au plus 500 crédits en 24 heures, tous comptes réunis. | 480 déjà ajoutés : 30 est refusé, 20 est accepté. | audit du 2026-12-25 |
| R11 | Corriger ne rend pas d'argent : le remboursement Mobile Money est hors de l'application. | | Q4 |

- S1 (R1, R8) : Étant donné un compte à 5 crédits, Quand l'admin ajoute 3 crédits « remboursement d'une tâche », Alors le solde est 8, le candidat voit « Correction par le support +3 », et le journal a la ligne.
- S2 (R2) : Étant donné un commentaire de 9 caractères, Quand l'admin envoie la correction, Alors c'est refusé ; à 10 caractères, accepté.
- S3 (R3) : Étant donné 2 crédits disponibles et 3 réservés, Quand l'admin retire 3, Alors c'est refusé (« solde insuffisant ») et rien n'est écrit.
- S4 (R4) : Quand l'admin ajoute 100, Alors accepté ; 101, refusé ; 0, refusé.
- S5 (R5) : Quand l'admin ajoute 5 en « geste commercial », Alors ces 5 crédits expirent 90 jours plus tard (UC-024).
- S6 (R6) : Étant donné un admin, Quand il corrige son propre solde, Alors c'est refusé.
- S7 (R7) : Étant donné un compte en cours de suppression, Quand l'admin le corrige, Alors c'est refusé.
- S8 (RC4) : Étant donné une correction de +3 envoyée, Quand le réseau coupe et qu'elle est renvoyée, Alors le solde n'augmente que de 3.
- S9 (R3, concurrence) : Étant donné 3 crédits, Quand une tâche réserve 3 crédits au même moment qu'un retrait de 3, Alors une seule des deux réussit ; le solde n'est jamais négatif.

## UC-077 Créer un pack de crédits pour un pays

**En tant qu'** admin, **je veux** créer un pack pour un pays, **pour** proposer un nouveau prix pendant la bêta.

| # | Règle | Exemple | Source |
|---|---|---|---|
| R1 | Un pack a : le pays, un nom FR et EN (Q9), un nombre de crédits, un prix, une position. La devise est celle du pays, jamais saisie. | Pack CM : 50 crédits, 4 000 → « 4 000 FCFA ». | R11 ; §6 |
| R2 | Crédits : entier de 1 à 1 000. Prix : entier de 1 à 100 000 000, en unité de la devise (le franc CFA n'a pas de décimales), et au moins 10 unités par crédit. | 0 crédit : refusé. Prix 0 : refusé. 100 crédits à 900 : refusé. | `[HYPOTHÈSE]` (bornes) ; §6 (unités mineures) |
| R3 | Avant d'enregistrer, l'admin voit le pack comme le candidat le verra, avec le prix par crédit. | « 50 crédits · 4 000 FCFA · 80 FCFA le crédit ». | `[HYPOTHÈSE]` (erreur de frappe sur un prix) |
| R4 | Un nouveau pack est créé **hors vente** ; il est mis en vente par UC-079. | | `[HYPOTHÈSE]` |
| R5 | Le pays doit exister. | | §6 |

- S1 (R1, R4) : Étant donné le Cameroun, Quand l'admin crée « 50 crédits, 4 000 », Alors le pack existe en XAF, hors vente, et les candidats ne le voient pas encore.
- S2 (R2) : Quand il saisit 0 crédit, ou 1 001, ou un prix de 0, Alors c'est refusé ; 1 et 1 000 crédits sont acceptés.
- S3 (R3) : Quand il saisit 25 000 au lieu de 2 500, Alors l'aperçu montre « 833 FCFA le crédit » avant l'enregistrement.

## UC-078 Modifier un pack

**En tant qu'** admin, **je veux** modifier le prix, les crédits, l'ordre ou la mise en avant d'un pack, **pour** régler les prix pendant la bêta.

| # | Règle | Exemple | Source |
|---|---|---|---|
| R1 | Mêmes bornes et même aperçu qu'à la création (UC-077 R2, R3). Le pays et la devise ne changent pas. | | |
| R2 | Un paiement déjà créé garde le prix et les crédits figés à sa création. | Paiement en attente à 2 500 pour 30 ; prix passé à 3 000 : il paie 2 500 et reçoit 30. | UC-023 R3 |
| R3 | Mettre un pack en avant retire la marque de l'autre pack du même pays. | Pro mis en avant : Standard ne l'est plus. | UC-022 R3 |
| R4 | Le nouveau prix vaut pour les candidats dès leur prochaine ouverture de l'onglet Crédits. | | |
| R5 | Un candidat qui paie un pack changé depuis son affichage est arrêté avant tout débit (`CREDIT_PACK_CHANGED`) et voit le nouveau prix. | Écran ouvert à 2 500, prix passé à 3 000 : aucun paiement n'est créé. | audit du 2026-12-25 |

- S1 (R2) : Étant donné un paiement en attente du pack Standard à 2 500, Quand l'admin passe le prix à 3 000 et que le fournisseur confirme 2 500, Alors le paiement est confirmé avec 30 crédits.
- S2 (R3) : Étant donné Standard mis en avant, Quand l'admin met Pro en avant, Alors seul Pro l'est.
- S3 (R4) : Étant donné le prix passé à 3 000, Quand un candidat du Cameroun ouvre Crédits, Alors il voit 3 000 FCFA.
- S4 (RC5) : Étant donné deux admins sur le même pack, Quand le second enregistre après le premier, Alors il est refusé (« modifié entre-temps »).

## UC-079 Retirer un pack de la vente, ou l'y remettre

**En tant qu'** admin, **je veux** retirer un pack de la vente ou l'y remettre, **pour** arrêter une offre sans perdre l'historique des paiements.

| # | Règle | Exemple | Source |
|---|---|---|---|
| R1 | Un pack ne se supprime jamais : il est retiré de la vente. Les paiements passés le gardent. | | UC-022 (conception) ; §9 |
| R2 | Un pack retiré n'est plus proposé ; un paiement déjà en attente sur ce pack peut encore être confirmé et crédité. | | UC-023 R11 |
| R3 | Retirer le dernier pack en vente d'un pays demande une confirmation : « La recharge sera fermée dans ce pays ». | Les candidats voient « La recharge n'est pas encore ouverte » (UC-022 R6). | Q10 |
| R4 | Un pack est mis en vente seulement s'il a des crédits et un prix valides (UC-077 R2). | | |

- S1 (R1, R2) : Étant donné un paiement en attente sur Découverte, Quand l'admin retire Découverte puis que le fournisseur confirme, Alors les 10 crédits arrivent, et Découverte n'est plus proposé.
- S2 (R3) : Étant donné un seul pack en vente au Cameroun, Quand l'admin le retire et confirme, Alors l'onglet Crédits affiche que la recharge n'est pas ouverte.
- S3 : Étant donné un pack retiré, Quand l'admin le remet en vente, Alors les candidats le revoient à sa position.

## UC-080 Ouvrir ou fermer un moyen de paiement dans un pays

**En tant qu'** admin, **je veux** fermer un opérateur Mobile Money en panne puis le rouvrir, **pour** que les candidats ne lancent pas de paiement voué à l'échec.

| # | Règle | Exemple | Source |
|---|---|---|---|
| R1 | Seuls les moyens déjà connus du pays s'ouvrent ou se ferment (au Cameroun : MTN MoMo, Orange Money). | | §6 ; Reporté (ajout d'opérateur) |
| R2 | Un moyen fermé n'est plus proposé ; un paiement déjà lancé avec lui peut encore être confirmé et crédité. | Orange Money fermé à 14 h ; paiement lancé à 13 h 58, confirmé à 14 h 03 : crédité. | UC-023 R4, R11 |
| R3 | Fermer le dernier moyen ouvert d'un pays demande une confirmation : « La recharge sera fermée dans ce pays ». | | Q11 |

- S1 (R2) : Étant donné un paiement Orange Money en attente, Quand l'admin ferme Orange Money puis que le fournisseur confirme, Alors les crédits arrivent ; un nouveau paiement Orange Money est refusé (`PAYMENT_METHOD_UNAVAILABLE`).
- S2 (R3) : Étant donné MTN MoMo seul ouvert, Quand l'admin le ferme, Alors il doit confirmer, puis la recharge est fermée au Cameroun.
- S3 : Étant donné Orange Money fermé, Quand l'admin le rouvre, Alors les candidats le revoient sur l'écran de paiement.

## UC-081 Modifier les réglages d'un pays

**En tant qu'** admin, **je veux** modifier les crédits de bienvenue et la langue par défaut d'un pays, **pour** ajuster l'offre de la bêta sans déploiement.

| # | Règle | Exemple | Source |
|---|---|---|---|
| R1 | Réglages modifiables : nombre de crédits de bienvenue (0 à 20), langue par défaut (FR ou EN). La devise ne se modifie pas une fois des packs ou des paiements créés. | Bienvenue 5 → 10 : accepté ; 21 : refusé. | §6 ; décision du user 2026-12-21 (5 crédits) ; `[HYPOTHÈSE]` (bornes) |
| R2 | Le nouveau nombre de crédits de bienvenue ne vaut que pour les numéros vérifiés **après** le changement ; rien n'est rendu ni repris aux autres. | Passé à 10 le 10 janvier : un numéro vérifié le 9 garde 5. | AUTH-03 ; UC-020 |
| R3 | 0 crédit de bienvenue est permis : plus aucun crédit offert dans ce pays. | | `[HYPOTHÈSE]` |

- S1 (R2) : Étant donné le Cameroun à 5, Quand l'admin passe à 10, Alors le prochain numéro vérifié reçoit 10 et les comptes existants ne changent pas.
- S2 (R1) : Quand il saisit 21, Alors refusé ; 20, accepté ; 0, accepté (R3).
- S3 (R1) : Étant donné le Cameroun avec des packs, Quand l'admin tente de changer la devise, Alors aucun moyen n'existe.

## UC-082 Enregistrer le coût de chaque appel IA (mécanisme)

**En tant que** responsable de la plateforme, **je veux** que chaque appel au fournisseur IA laisse son coût, **pour** suivre la marge IA (cible : coût IA inférieur à 30 % du revenu).

Aujourd'hui le nombre de jetons n'est écrit que dans les logs : rien n'est gardé par action.

| # | Règle | Exemple | Source |
|---|---|---|---|
| R1 | Chaque appel IA garde : l'action (CV global, import, CV adapté, lettre, amélioration, reformulation, transcription, lecture d'offre, retouche photo…), le modèle, la version du prompt, les jetons lus et écrits, le coût, l'issue (réussi, refusé par la validation R7, refusé par l'anti-invention R5, échec du fournisseur), le compte, le pays, la date. | CV adapté : modèle X, `cv-assistant/v2`, 3 200 jetons lus, 1 100 écrits, 0,0012 USD, réussi. | §7, §8 (étape 5), §9 (`AiJobs`) |
| R2 | Les appels gratuits pour le candidat (lecture d'offre, reformulation, score…) sont aussi gardés. | Lecture d'une offre : 0 crédit, mais un coût. | §14 (cache, suivi du coût par action) ; Q14 |
| R3 | Une nouvelle tentative (R7) est un second appel, avec son propre coût. | Sortie invalide puis réussie : deux appels, deux coûts, une action. | R7 |
| R4 | Le coût se calcule avec le tarif du modèle en vigueur le jour de l'appel ; un changement de tarif ne réécrit pas le passé. | | `[HYPOTHÈSE]` ; Q13 |
| R5 | Le coût d'un appel est gardé même si le compte est ensuite supprimé (sans donnée personnelle après la purge). | | `[HYPOTHÈSE]` |
| R6 | Une lecture d'offre resservie depuis le cache (R12) ne coûte rien et ne crée pas d'appel. | | R12 |
| R7 | Si le fournisseur ne dit pas le nombre de jetons, l'appel est gardé avec « coût inconnu », jamais 0. | | `[HYPOTHÈSE]` |

- S1 (R1) : Étant donné un CV adapté réussi, Quand la tâche se termine, Alors un appel est gardé avec l'action, le modèle, la version du prompt, les jetons et le coût.
- S2 (R3) : Étant donné une sortie IA invalide puis une seconde réussie, Quand la tâche se termine, Alors deux appels sont gardés pour la même action.
- S3 (R2) : Étant donné une lecture d'offre par texte, Quand elle réussit, Alors son coût est gardé, sans crédit débité.
- S4 (R6) : Étant donné un lien déjà lu, Quand un autre candidat le colle, Alors aucun appel n'est gardé.
- S5 (R7) : Étant donné un fournisseur qui ne rend pas les jetons, Quand l'appel réussit, Alors le coût est « inconnu ».

## UC-083 Voir le tableau des coûts IA

**En tant qu'** admin, **je veux** voir ce que coûte l'IA, par action et par période, **pour** vérifier que la marge de la bêta est conforme.

| # | Règle | Exemple | Source |
|---|---|---|---|
| R1 | Sur une période choisie (jour, 7 jours, 30 jours, dates libres) : nombre d'appels, coût total, coût moyen par action, taux d'échec, par action, par modèle, par version de prompt, par pays et par langue. | « CV adapté : 412 appels, 0,49 USD, 0,0012 USD par CV, 3 % d'échecs. » | §13 (par pays et par langue) ; §14 |
| R2 | Le tableau met en face le revenu des paiements confirmés de la période et le ratio coût IA / revenu. | « Coût IA 12 USD, revenu 250 000 FCFA, ratio 3 % ». | §1, §13 (« moins de 30 % ») ; Q13 |
| R3 | Les appels à coût inconnu sont comptés à part, jamais comme 0. | | UC-082 R7 |
| R4 | Lecture seule ; aucun compte n'y est nommé. | | §7 (données minimales) |

- S1 (R1) : Étant donné 10 CV adaptés et 5 lectures d'offre hier, Quand l'admin choisit « hier », Alors il voit deux lignes avec leurs nombres et leurs coûts.
- S2 (R2) : Étant donné 12 USD d'IA et 250 000 FCFA confirmés, Quand il ouvre le tableau, Alors il voit le ratio calculé avec le taux de Q13.
- S3 (R3) : Étant donné 2 appels à coût inconnu, Quand il ouvre le tableau, Alors il voit « 2 appels sans coût connu ».
- S4 : Étant donné une période sans appel, Quand il l'ouvre, Alors il voit un état vide.

## UC-084 Choisir la version active d'un prompt

**En tant qu'** admin, **je veux** choisir quelle version d'un prompt est utilisée, **pour** revenir à la version précédente si une nouvelle coûte trop ou échoue trop.

| # | Règle | Exemple | Source |
|---|---|---|---|
| R1 | Chaque prompt (assistant CV, lecteur d'offres, retouche photo…) a une ou plusieurs versions ; une seule est active à la fois. | `cv-assistant/v1` et `v2` ; v2 active. | §8 (prompt versionné) |
| R2 | L'admin choisit l'active parmi les versions existantes ; il n'écrit pas de texte de prompt (Q12). | | Q12 |
| R3 | La nouvelle version vaut pour les tâches lancées **après** le changement ; une tâche en cours finit avec la sienne. | | `[HYPOTHÈSE]` |
| R4 | Quelle que soit la version, la sortie reste validée (R7) et l'anti-invention (R5) reste appliquée ; aucune version ne peut les désactiver. | | R5, R7 |
| R5 | Pour chaque version, l'admin voit son coût moyen et son taux d'échec (UC-083). | | §14 |

- S1 (R1, R3) : Étant donné v2 active et une tâche en cours, Quand l'admin active v1, Alors la tâche en cours finit en v2 et la suivante utilise v1.
- S2 (R4) : Étant donné v1 active, Quand l'IA invente un employeur, Alors la sortie est refusée comme avec v2.
- S3 (R2) : Étant donné l'écran des prompts, Quand l'admin le consulte, Alors il voit les versions, l'active, leur coût et leurs échecs, sans champ de texte.

## UC-085 Voir les indicateurs de la bêta

**En tant qu'** admin, **je veux** voir les indicateurs de succès, **pour** décider du passage au lancement public (condition : testeurs satisfaits, marge IA conforme).

| # | Règle | Exemple | Source |
|---|---|---|---|
| R1 | Indicateurs, sur une période, par pays et par langue : activation (inscrits qui terminent leur CV global), conversion (inscrits qui rechargent au moins une fois), réachat (payeurs qui rechargent une 2e fois dans les 60 jours), CV adaptés par payeur et par mois, échec de lecture de lien, coût IA / revenu. | Activation 58 % (cible 60 %). | §13 |
| R2 | Chaque indicateur montre sa cible du PRD, marquée « à valider ». | | §13 |
| R3 | Satisfaction et temps jusqu'au premier PDF ne sont pas mesurables aujourd'hui : affichés « non mesuré ». Le parrainage se mesure depuis UC-106 (2026-12-25). | | Q15 |
| R4 | Uniquement des nombres agrégés ; aucun compte nommé. | | §7 |

- S1 (R1) : Étant donné 100 inscrits dont 58 avec un CV global, Quand l'admin ouvre les indicateurs, Alors l'activation vaut 58 %, cible 60 %.
- S2 (R3) : Quand il ouvre les indicateurs, Alors satisfaction et temps jusqu'au premier PDF sont « non mesuré ».
- S3 (R1) : Étant donné un filtre « EN », Quand il l'applique, Alors les indicateurs ne comptent que les comptes en anglais.

## UC-086 Consulter le journal des actions d'administration

**En tant qu'** admin, **je veux** consulter le journal, **pour** savoir qui a changé un prix ou corrigé un solde.

| # | Règle | Exemple | Source |
|---|---|---|---|
| R1 | Liste du plus récent au plus ancien, filtrable par période, par admin, par genre d'action et par compte concerné. | « Corrections de solde de la semaine ». | `[HYPOTHÈSE]` |
| R2 | Lecture seule (UC-073 R2). | | |

- S1 (R1) : Étant donné trois corrections et un changement de prix cette semaine, Quand l'admin filtre « corrections de solde », Alors il voit les trois, de la plus récente à la plus ancienne.
- S2 (R2) : Quand il consulte une ligne, Alors aucune action de modification n'est proposée.

## Pays et langue

- **Varie par pays** (réglé par l'admin, en base) : packs, prix et leur ordre, pack mis en avant, moyens de paiement ouverts, crédits de bienvenue, langue par défaut. La devise est celle du pays.
- **Varie par langue** : les textes de l'espace admin (langue du compte de l'admin) ; le nom des packs (Q9) ; les indicateurs se filtrent par langue.
- **Ne varie pas** : le coût en crédits des actions (R11, RC7) ; un crédit vaut un crédit partout ; le coût IA est en une seule devise (Q13).

## Hors périmètre

- Voir la partie « Reporté » du découpage.
- Modifier le coût en crédits des actions (RC7, Q18).
- Paiement par carte (PAY-01, autre cas d'usage).
- Lire ou modifier le contenu des CV, lettres, offres et photos d'un candidat (Q7).
- Export des données d'un candidat (demande du candidat lui-même, PRD §7).

## Questions ouvertes

| # | Question | Recommandation | Alternative | Réponse du user |
|---|---|---|---|---|
| Q1 | Qui accorde le rôle admin ? | Seul l'exploitant, hors de l'application (commande d'exploitation sur le serveur) ; aucun admin ne nomme un autre admin pendant la bêta. | Un admin nomme d'autres admins depuis l'espace (journalisé). || Proposition validée par le user (2026-12-23) |
| Q2 | Que faut-il pour être admin ? | Un numéro vérifié. Une vérification renforcée (code demandé à chaque ouverture de l'espace) est notée avant le lancement public. | Code OTP exigé à chaque ouverture de l'espace dès la bêta. || Proposition validée par le user (2026-12-23) |
| Q3 | Un seul niveau d'admin ? | Oui pour la bêta. | Rôles séparés : support (lecture, corrections) et finance (prix, packs). || Proposition validée par le user (2026-12-23) |
| Q4 | « Remboursements manuels » (PRD §10) : des crédits ou de l'argent ? | Des crédits seulement (UC-076). L'argent se rend hors de l'application, chez l'agrégateur. | Rendre l'argent Mobile Money depuis l'admin (dépend de l'agrégateur). || Proposition validée par le user (2026-12-23) |
| Q5 | Motifs de correction et échéance des crédits ajoutés ? | Liste fermée de 4 motifs ; sans échéance, sauf « geste commercial » qui expire à 90 jours comme les crédits offerts (R10). | Tout sans échéance. || Proposition validée par le user (2026-12-23) |
| Q6 | Plafond d'une correction, et correction de son propre solde ? | 100 crédits au plus par correction ; jamais son propre solde. | Pas de plafond ; ou validation par un second admin au-delà. || Proposition validée par le user (2026-12-23) |
| Q7 | L'admin voit-il le contenu des CV, lettres et offres d'un candidat ? | Non (données minimales). | Lecture seule, journalisée, sur demande du candidat. || Proposition validée par le user (2026-12-23) |
| Q8 | L'ouverture d'une fiche de support est-elle journalisée ? | Oui (données personnelles). | Seules les modifications sont journalisées. || Proposition validée par le user (2026-12-23) |
| Q9 | Nom d'un pack : traduit depuis un code fixe (`discovery`, `standard`, `pro`, UC-022) ou saisi en FR et EN par l'admin ? | Saisi en FR et EN par l'admin (PRD §6 : rien en dur). Change une règle de UC-022, fiche validée : à accepter. | Liste de codes fixes ; un nouveau nom demande un déploiement. || Proposition validée par le user (2026-12-23) |
| Q10 | Peut-on retirer le dernier pack en vente d'un pays ? | Oui, avec confirmation (la recharge se ferme). | Refuser. || Proposition validée par le user (2026-12-23) |
| Q11 | Peut-on fermer le dernier moyen de paiement d'un pays ? | Oui, avec confirmation. | Refuser. || Proposition validée par le user (2026-12-23) |
| Q12 | Prompts : l'admin choisit seulement la version active, ou écrit une nouvelle version dans l'admin ? | Choisir parmi les versions livrées et testées (R5, R7 vérifiés par les tests). Écrire depuis l'admin : après la bêta. | Écriture libre dans l'admin, avec un essai sur un exemple avant activation. || Proposition validée par le user (2026-12-23) |
| Q13 | Coût IA : quelle devise, quel tarif par modèle, quel taux pour le ratio avec un revenu en FCFA ? | Coût en USD (PRD §9 `CostUsd`) ; tarif par modèle réglé en base ; taux USD → devise du pays réglé par l'admin. | Ratio non calculé : coût et revenu affichés côte à côte. || Proposition validée par le user (2026-12-23) |
| Q14 | Les appels gratuits pour le candidat comptent-ils dans le coût IA ? | Oui, tous. | Seulement les actions payantes. || Proposition validée par le user (2026-12-23) |
| Q15 | Indicateurs non mesurables aujourd'hui (satisfaction : aucune note ; premier PDF : téléchargements non enregistrés ; parrainage : Referral à faire) ? | Les afficher « non mesuré » pour la bêta ; ajouter la note et l'enregistrement des téléchargements dans des cas d'usage à part. | Les ajouter avant la bêta. || Proposition validée par le user (2026-12-23) |
| Q16 | Ajouter et ouvrir un pays, modèles par pays : reportés avant la vague 2 ? | Oui. | Les faire dès la bêta. || Proposition validée par le user (2026-12-23) |
| Q17 | Suspendre un compte (fraude aux crédits offerts, UC-020 m1) ? | Reporter, absent du PRD ; une correction négative suffit pendant la bêta. | Cas d'usage « suspendre un compte » dès la bêta. || Proposition validée par le user (2026-12-23) |
| Q18 | Le coût en crédits des actions (PRD §5) est-il réglable par l'admin ? | Non : il reste fixé (R11), un changement est une décision produit avec déploiement. | Réglable par l'admin, identique pour tous les pays. || Proposition validée par le user (2026-12-23) |

**Problèmes relevés dans le cahier des charges** :

- §10 « remboursements manuels » : ne dit pas s'il s'agit de crédits ou d'argent (Q4).
- §12 « réglage des prix » : prix des packs ou coût des actions ? R11 fixe seulement que le coût des actions est identique partout (Q18).
- §13 : trois indicateurs n'ont aucune donnée source dans le MVP (Q15) ; « suivi par pays et par langue » sans dire si la langue est celle de l'interface ou du CV (recommandation : celle du compte).
- §9 `AiJobs.CostUsd` suppose une tâche par appel ; les appels sans tâche (reformulation, transcription) et les nouvelles tentatives demandent un coût par appel (UC-082 R2, R3).
- Le PRD ne décrit aucun écran admin ni comment on devient admin.

---

# Partie 2 : conception (`backend-architecture`)

**Statut** : validée par le user le 2026-12-23, écrite du 2026-12-23 au 2026-12-25. Écart avec les écrans : A07 (coûts IA) propose trois périodes toutes prêtes ; l'API accepte n'importe quelles dates, sur 366 jours au plus. Aucune règle de la partie 1 n'est changée ; ce que la partie 1 ne dit pas est dans les questions techniques.

## Principes de découpage

- **Chaque écriture vit dans le module qui possède la donnée** : le rôle et la langue par défaut dans `Identity` ; packs, moyens de paiement, crédits de bienvenue, taux USD et corrections de solde dans `Billing` ; appels IA, tarifs et prompts dans `Ai`. Les endpoints sont tous sous `/api/v1/admin` (`Api/Admin/AdminEndpoints.cs`) et envoient les commandes publiques de ces modules (`Application/<Module>/Commands`), ce que les règles de dépendance permettent.
- **Le module `Admin` possède** le journal (`AdminAuditEntry`) et **toutes les lectures d'administration** (recherche, fiche, coûts, indicateurs, listes des réglages). Ces lectures croisent plusieurs modules : SQL pur dans `Infrastructure/Admin/Readers`, en lecture seule, sans filtre `user_id` (rôle admin, cas transverse légitime de `ddd` §11). Exception à noter dans `docs/domains.md`.
- **Journal dans la même transaction (RC3)** : chaque méthode d'agrégat appelée par un admin enregistre un événement de domaine qui implémente `IAdministrativeAction` (`Domain/Shared`, utilisé par `Identity`, `Billing`, `Ai`) ; l'abonné synchrone `WhenAdministrativeActionTaken` (`Application/Admin/Subscribers`) envoie `RecordAdminActionCommand`, qui rejoint la transaction en cours. C'est l'exception `ddd` §5 (un `IDomainEvent` dont l'abonné écrit un autre agrégat dans la même transaction, parce qu'une règle l'exige). Le projet n'a encore aucun abonné synchrone : le pas 1 le crée.
- **Idempotence (RC4)** : une modification « régler à une valeur » est idempotente par sa valeur (si l'état demandé est déjà l'état courant, rien ne change, aucune ligne au journal, succès, avant même le contrôle de version) ; la création d'un pack porte un id généré par le front (rejeu identique : même réponse) ; la correction de solde (un delta) exige `Idempotency-Key`.
- **Concurrence (RC5)** : chaque requête de modification porte la `version` lue ; l'agrégat refuse une version périmée (`ConcurrencyConflictError`, 409 `CONCURRENCY_CONFLICT`), et le verrou optimiste en base tranche les courses.

## Socle partagé (pas 0 et 1)

| Pièce | Où | Rôle |
|---|---|---|
| `Aggregate` (base) | `Domain/Shared` | événements, `Version`, `IsNew`, `ThrowIfStale(expectedVersion)` ; `AggregateRoot` (clé `Guid`) en hérite. Sert aux agrégats à clé texte : `Country` (`CM`), `BillingCountry` (`CM`), `UsdExchangeRate` (`XAF`), `ActivePromptVersion` (`cv-assistant`). Refactoring sans changement de comportement |
| `IAdministrativeAction : IDomainEvent` | `Domain/Shared` | `Guid? ActorId` (null : l'exploitant), `string Action`, `string TargetId`, `IReadOnlyList<AuditedChange> Changes`, `string? Reason` |
| `AuditedChange(string Field, string? Before, string? After)` | `Domain/Shared` | une valeur avant et après, déjà mise en texte invariant (`2500`, `fr`, `true`) |
| `IDomainEventSubscriber<TEvent>` | `Application/Shared` | abonné synchrone ; reçoit aussi les événements qui implémentent `TEvent` (interface) |
| Distribution synchrone | `Infrastructure/Shared` | `OutboxWriter.Add` garde les événements non intégration dans un tampon (scoped) au lieu de lever ; `TransactionalCommandDispatcher`, au niveau de la commande la plus externe, vide le tampon après le handler et appelle les abonnés (en boucle tant qu'il en reste), puis fait l'unique `SaveChanges`. Un événement sans abonné lève toujours (garde-fou actuel) |

## UC-070, UC-071, UC-072 : rôle admin

### Agrégat

`User` (Identity) gagne un enfant 1-1 `AdminRole` (date d'attribution) :

| Méthode | Règle | Erreur (code) | Événement |
|---|---|---|---|
| `GrantAdminRole(Guid? actorId, DateTimeOffset now)` | UC-070 R2 numéro présent (un numéro n'est stocké qu'après OTP, donc vérifié) ; R3 compte en cours de suppression refusé ; R4 déjà admin : rien, `false` | `ADMIN_REQUIRES_VERIFIED_PHONE` (422), `ACCOUNT_DELETION_PENDING` (422, erreur existante) | `AdminRoleGranted` (`admin_role.granted`) |
| `RevokeAdminRole(Guid? actorId, DateTimeOffset now)` | UC-071 R3 sans rôle : rien, `false` ; le compte garde CV et crédits (R2) | aucune | `AdminRoleRevoked` (`admin_role.revoked`) |

Compte inconnu : `UserNotFound` (existante). UC-071 R4 (suppression) : rien à écrire, `GetAccountAccess` ferme déjà le compte.

### Table

| Table | Colonnes (type) | Nombre | Clés, contraintes |
|---|---|---|---|
| `user_admin_roles` (nouvelle) | `user_id` uuid, `granted_at` timestamptz | 2 | PK `user_id`, FK `users` ON DELETE CASCADE. Présence = admin ; retrait = `DELETE` (l'historique est au journal) |

### Accorder et retirer sans route (R1)

**Commande d'exploitation dans l'exécutable de l'API**, sans écran ni route : `Program.cs`, après `Build()` et avant `Run()`, reconnaît `admin grant-role` et `admin revoke-role` :

```
dotnet CvIa.Api.dll admin grant-role --phone +237699000000     # ou --user <uuid>
dotnet CvIa.Api.dll admin revoke-role --user <uuid>
```

`OperatorCommands` (`Api/Shared/Operator`) ouvre une portée DI, envoie `GrantAdminRoleCommand` ou `RevokeAdminRoleCommand` (Identity) par `ICommandDispatcher`, écrit le `code` du résultat (`granted`, `already_admin`, `ADMIN_REQUIRES_VERIFIED_PHONE`…) sans le numéro, et quitte avec 0 ou 1. Aucun service hébergé ne démarre. Justification : seule une personne qui a un accès shell au serveur et la chaîne de connexion (l'exploitant) peut l'exécuter ; elle réutilise le domaine, la transaction et le journal (acteur `null` = « exploitant ») ; aucun projet ni paquet de plus. Un script SQL contournerait R2, R3 et le journal.

### Vérification à chaque demande (RC1, RC2)

1. `GetAccountAccessQuery` (déjà lue par `OnTokenValidated` à chaque requête authentifiée) rend `Exists`, `IsBeingDeleted`, `IsAdmin` (une seule requête SQL : `users`, `user_deletions`, `user_admin_roles`). `IsOpen` reste `Exists && !IsBeingDeleted`.
2. `OnTokenValidated` retire tout claim `cvia_admin` reçu, puis ajoute `cvia_admin=true` seulement si `IsOpen && IsAdmin`. Le JWT n'en porte jamais : le rôle se lit en base à chaque demande, un retrait vaut dès la demande suivante.
3. Politique `Admin` (`RequireClaim("cvia_admin")`) sur le groupe `/api/v1/admin`.
4. `AdminAuthorizationResultHandler : IAuthorizationMiddlewareResultHandler` : un refus de la politique `Admin` répond **404** (même ProblemDetails qu'une route inconnue), jamais 403. Non connecté : 401, le front envoie vers la connexion (UC-072 S3).
5. `GET /api/v1/me` rend `isAdmin` (LEFT JOIN `user_admin_roles` dans `EfMeReader`, déjà en SQL) : le front affiche l'entrée « Administration » (UC-072 R1, R3).

UC-072 R4 (les entrées de l'accueil) : écran seulement, aucune route.

## UC-073, UC-086 : journal

### Agrégat

`AdminAuditEntry` (`Domain/Admin`), insertion seule : `Record(id, actorId?, action, targetId, changes, reason?, occurredAt)`. Invariants : `action` dans la liste fermée ci-dessous ; au plus 20 changements ; `field` ≤ 40, valeurs ≤ 200, `reason` ≤ 500 caractères. Aucune méthode de modification ; le repository `IAdminAuditRepository` n'a que `Add`.

Actions (contrat, CHECK en base) : `admin_role.granted`, `admin_role.revoked`, `support_view.opened`, `credits.adjusted`, `credit_pack.added`, `credit_pack.revised`, `credit_pack.featured`, `credit_pack.put_on_sale`, `credit_pack.withdrawn`, `payment_method.opened`, `payment_method.closed`, `country.welcome_bonus_set`, `country.default_language_set`, `currency.usd_rate_set`, `prompt.version_activated`.

### Tables

| Table | Colonnes (type) | Nombre | Clés, contraintes, index |
|---|---|---|---|
| `admin_audit_entries` | `id` uuid, `actor_id` uuid NULL, `action` text, `target_id` text, `reason` text NULL, `occurred_at` timestamptz | 6 | PK `id` (backend) ; CHECK `action` ; **aucune FK vers `users`** : la ligne survit à la purge du compte (UC-073 R5) et ne contient que des identifiants (R3) ; index `(occurred_at DESC, id DESC)` et `(action, occurred_at DESC, id DESC)` |
| `admin_audit_changes` | `entry_id` uuid, `field` text, `before` text NULL, `after` text NULL | 4 | PK `(entry_id, field)`, FK `admin_audit_entries` |

Immuabilité (R2) : trigger `BEFORE UPDATE OR DELETE` sur les deux tables qui lève une erreur (SQL écrit à la main dans la migration). `TRUNCATE` des tests n'est pas concerné.

Ce qui va dans `reason` : le commentaire d'une correction de solde (UC-076). `target_id` : uuid d'un compte ou d'un pack, `CM/orange_money`, `CM`, `XAF`, `cv-assistant`.

### Lecture (UC-086)

`GET /api/v1/admin/audit-entries?action=&page=&size=` : `action` facultatif (liste blanche), pages numérotées (`size` 1 à 50, 10 par défaut ; une page qui n'existe pas devient la plus proche), à la place du curseur depuis le 2027-01-01. Réponse `{ entries: [{ id, occurredAt, actorId (null = exploitant), action, targetId, reason, changes: [{ field, before, after }] }], page, total }`. SQL pur (deux tables), index ci-dessus. Aucune route d'écriture (R2).

## UC-074, UC-075 : retrouver un compte, fiche de support

### UC-074

`POST /api/v1/admin/accounts/search` (POST : le numéro ou l'e-mail ne passe jamais dans une URL ni dans un log d'accès).

- `Request` : `phoneNumber` (texte, ≤ 20) avec `countryCode` facultatif, **ou** `email` (≤ 254), **ou** `userId` (uuid) ; exactement un des trois (400 sinon).
- Numéro : commence par `+` : E.164 ; sinon numéro national, normalisé par `Country.ParsePhoneNumber` du pays donné (« 699 » : 422 `PHONE_NUMBER_INVALID`, existant, UC-074 R1). E-mail : comparé en minuscules aux adresses **vérifiées** (T8).
- `Response` 200 : `{ accounts: [{ userId, countryCode, uiLanguage, registeredAt, deletionRequestedAt }] }` (0 ou 1 ligne) ; ni numéro ni e-mail dans la réponse. Un compte effacé n'existe plus (R2), un compte en suppression porte `deletionRequestedAt` (R3).
- Lecture : SQL pur (`users`, `user_registrations`, `user_emails`, `user_deletions`) par les index uniques existants (`ux_users_phone_number`, `ux_user_emails_verified_email`).
- Limiteur `admin-search` : 30 par minute et par admin (énumération).

### UC-075

`POST /api/v1/admin/accounts/{userId}/views` : 200 `SupportAccountView`. POST parce que l'ouverture **écrit** une ligne au journal (Q8, UC-073 R4) : la commande `OpenSupportAccountView` (Admin) vérifie que le compte existe (404 `ACCOUNT_NOT_FOUND` sinon), ajoute `support_view.opened` (cible : le compte), puis lit la fiche par la query `GetSupportAccountView` et la renvoie, dans la même transaction.

Contenu (R1), sans contenu de CV, lettre, offre, photo ni numéro payeur (R2) :

| Bloc | Champs | Source |
|---|---|---|
| Compte | `registeredAt`, `countryCode`, `uiLanguage`, `hasVerifiedPhone`, `hasGoogle`, `hasVerifiedEmail`, `deletionRequestedAt`, `isAdmin` | `users`, `user_registrations`, `user_emails`, `user_google_identities`, `user_deletions`, `user_admin_roles` |
| Solde | `available`, `offered`, `nextOfferedExpiry` | `credit_balances`, `credit_entries` (lots offerts non échus) |
| Mouvements | 500 derniers, montrés page par page : `kind`, `amount`, `createdAt`, `expiresAt`, `adjustmentReason` (sans commentaire) | `credit_entries`, `credit_adjustments` |
| Paiements | 200 derniers, page par page : `requestedAt`, nom du pack (langue de l'admin), `credits`, `amountMinor`, `currency`, `method`, `providerRef`, statut déduit (même règle que `GetMyPayment`) | `payments`, `payment_states`, `payment_collections`, `payment_launches`, `payment_completed_steps`, `credit_pack_names` |
| Tâches IA | 200 dernières, page par page : `requestedAt`, `kind`, statut déduit, `errorCode`, `reservedCredits`, issue de la réservation (`debited`, `refunded`, aucune) | `ai_jobs`, `ai_job_completed_steps`, `credit_reservations`, `credit_reservation_completed_steps` |

Lecture : `SqlSupportAccountViewReader`, une requête SQL par bloc, chacune filtrée par `user_id = {userId}` (les index existants commencent par `user_id`). Lecture seule (R3).

## UC-076 : corriger le solde

### Agrégat

`CreditAccount.Adjust(Guid entryId, int amount, CreditAdjustmentReason reason, Guid adminId, bool accountBeingDeleted, DateTimeOffset now)` :

| Règle | Où | Erreur (code) |
|---|---|---|
| R1 nouvelle ligne `adjustment` au grand livre | agrégat | |
| R3 jamais négatif ; les réservés sont déjà hors de `Available` | agrégat + `ck_credit_balances_available` + verrou optimiste (S9) | `INSUFFICIENT_CREDITS` (422, existant) |
| R4 entier non nul, de -100 à +100 | agrégat (et `[Range]` dans la `Request`) | `CREDIT_ADJUSTMENT_OUT_OF_RANGE` (422) |
| R5 « geste commercial » positif : crédits offerts (`Offered += amount`), échéance `now + 90 jours` ; les autres motifs : sans échéance | agrégat | |
| R6 `adminId == UserId` refusé | agrégat | `CREDIT_ADJUSTMENT_OWN_ACCOUNT` (422) |
| R7 compte en suppression | agrégat (drapeau lu par le handler dans `GetAccountAccessQuery`) | `ACCOUNT_DELETION_PENDING` (422) |
| R2 motif dans la liste ; commentaire 10 à 500 caractères | `Request` (enum, `[MinLength(10)]`, `[MaxLength(500)]`) | 400 |
| Retrait : quelle part du solde part d'abord | agrégat | voir T6 |

Compte inconnu : 404 `ACCOUNT_NOT_FOUND`. Compte sans aucun mouvement : `CreditAccount.Open` puis `Adjust` (un retrait y donne `INSUFFICIENT_CREDITS`). Événement `CreditsAdjusted` (`IAdministrativeAction`, `credits.adjusted`, cible : le compte ; changements `amount`, `reason`, `available` avant/après ; `Reason` = commentaire).

Motifs (`CreditAdjustmentReason`) : `task_refund`, `uncredited_payment`, `commercial_gesture`, `error_reversal`.

### Tables

| Table | Colonnes (type) | Nombre | Clés, contraintes |
|---|---|---|---|
| `credit_entries` (modifiée) | inchangées | 7 | CHECK `kind` élargi à `adjustment` ; l'index partiel `ix_credit_entries_welcome_expires` devient `ix_credit_entries_offered_expires` (`WHERE expires_at IS NOT NULL`) |
| `credit_adjustments` (nouvelle) | `entry_id` uuid, `user_id` uuid, `admin_id` uuid, `reason` text, `idempotency_key` text | 5 | PK `entry_id` FK `credit_entries` ; FK `users` CASCADE (purgée avec le compte, comme le grand livre) ; pas de FK sur `admin_id` ; CHECK `reason` ; UNIQUE `(admin_id, idempotency_key)` |

Le commentaire n'est écrit qu'au journal (`admin_audit_entries.reason`), jamais au grand livre ni dans une réponse au candidat (R8). `GetMyCredits` rend `kind = adjustment`, que le front affiche « Correction par le support ».

UC-024 : `WelcomeBonusExpirer` et `OpenOfferedLots` traitent tout lot offert (`welcome_bonus` ou `adjustment` positif avec échéance) ; `ExpireWelcomeBonus` accepte ces deux natures. Le geste commercial expire donc comme les crédits de bienvenue (S5).

### Contrat

`POST /api/v1/admin/accounts/{userId}/credit-adjustments`, en-tête **`Idempotency-Key` requis** (format de `IdempotencyKeys` de Billing).

- `Request` : `amount` (int), `reason` (enum), `comment` (string).
- `Response` 201 : `{ entryId, available, offered }` ; id du mouvement généré par le backend.
- Rejeu de la même clé par le même admin : même réponse (lecture de `credit_adjustments` par la clé) ; même clé, autre corps : 409 `IDEMPOTENCY_KEY_REUSED` (erreur existante ; son message parle d'un paiement, à généraliser en « une autre demande »).
- Erreurs : 400, 401, 404, 409 (`CONCURRENCY_CONFLICT`, clé), 422 (codes ci-dessus).

| Moment | Écriture au grand livre | Montant |
|---|---|---|
| Correction acceptée | une ligne `adjustment`, `source_id` null, échéance seulement pour un geste commercial | signé, -100 à +100 |
| Échéance d'un geste commercial (UC-024) | une ligne `expiry`, `source_id` = la ligne `adjustment` | ce qui en reste, négatif ou 0 |

## UC-077 à UC-080 : packs et moyens de paiement

### Agrégat

**`BillingCountry`** (`Domain/Billing`, clé : code pays) : les réglages de recharge d'un pays, qui doivent rester cohérents ensemble (un seul pack mis en avant, « dernier pack en vente », « dernier moyen ouvert », positions). Il porte les crédits de bienvenue, le pack mis en avant, les packs (avec leurs noms FR et EN) et les moyens de paiement ; une seule `version` (T3).

| Méthode | Règles | Erreur (code) | Événement (`IAdministrativeAction`) |
|---|---|---|---|
| `AddPack(packId, nameFr, nameEn, credits, priceMinor, actorId, now)` | UC-077 R1 la devise est celle du pays, jamais saisie ; R2 crédits 1 à 1 000, prix > 0 ; R4 créé hors vente ; position : à la fin | `CREDIT_PACK_CREDITS_OUT_OF_RANGE`, `CREDIT_PACK_PRICE_INVALID` (422) | `CreditPackAdded` |
| `RevisePack(packId, nameFr, nameEn, credits, priceMinor, position, actorId, now)` | UC-078 R1 mêmes bornes, pays et devise fixes ; nouvelle position : les autres packs se décalent (1..n) | mêmes ; `CREDIT_PACK_NOT_FOUND` (404, existant) | `CreditPackRevised` (seulement les champs changés) |
| `FeaturePack(packId?, actorId, now)` | UC-078 R3 un seul pack mis en avant par pays (`null` : aucun) | `CREDIT_PACK_NOT_FOUND` | `CreditPackFeatured` |
| `PutPackOnSale(packId, actorId, now)` | UC-079 R4 crédits et prix valides (vrai par construction, vérifié quand même) | `CREDIT_PACK_NOT_FOUND` | `CreditPackPutOnSale` |
| `WithdrawPack(packId, confirmCloseTopUp, actorId, now)` | UC-079 R1 jamais supprimé ; R3 dernier pack en vente sans confirmation refusé | `LAST_CREDIT_PACK_ON_SALE` (422) | `CreditPackWithdrawn` |
| `OpenPaymentMethod(method, actorId, now)` / `ClosePaymentMethod(method, confirmCloseTopUp, actorId, now)` | UC-080 R1 seuls les moyens connus du pays ; R3 dernier moyen ouvert sans confirmation refusé | `PAYMENT_METHOD_NOT_FOUND` (404), `LAST_PAYMENT_METHOD_OPEN` (422) | `PaymentMethodOpened`, `PaymentMethodClosed` |
| `SetWelcomeBonus(credits, actorId, now)` (UC-081) | R1 0 à 20 ; R2 vaut pour les numéros vérifiés après : rien n'est recalculé | `WELCOME_BONUS_OUT_OF_RANGE` (422) | `WelcomeBonusSet` |

Toutes prennent la `version` attendue ; un réglage identique à l'état courant ne change rien (RC4). La confirmation (UC-079 R3, UC-080 R3) : le front envoie sans confirmation, reçoit le 422, demande à l'admin, renvoie avec `confirmCloseTopUp: true`.

Côté candidat :

- UC-078 R2, UC-079 R2, UC-080 R2 : un paiement créé garde son prix et ses crédits figés (`payments`, UC-023) ; la confirmation ne relit ni le pack ni le moyen. Rien à changer.
- `IPaymentCatalog.FindPack` ne rend qu'un pack **en vente** ; sinon `StartPayment` refuse avec `CREDIT_PACK_UNAVAILABLE` (422, T11). `ProviderFor` ne rend qu'un moyen **ouvert** ; sinon `PAYMENT_METHOD_UNAVAILABLE` (existant, UC-080 S1).
- `GetMyCreditPacks` (UC-022) : seuls les packs en vente, le **nom** dans la langue du compte (Q9) au lieu du `code`, `isFeatured` lu dans `billing_countries.featured_pack_id`. Le reader passe en SQL pur (trois tables). Contrat front de UC-022 modifié : `code` devient `name`.
- `GetMyPaymentMethods` : seuls les moyens ouverts.

### Tables

| Table | Colonnes (type) | Nombre | Clés, contraintes, index |
|---|---|---|---|
| `billing_countries` (modifiée) | `country_code` char(2), `welcome_bonus_credits` int, `currency` char(3), **`featured_pack_id` uuid NULL**, **`version` int** | 5 | FK composée `(country_code, featured_pack_id)` vers `credit_packs (country_code, id)` (un pack d'un autre pays est impossible) ; CHECK `welcome_bonus_credits BETWEEN 0 AND 20` (l'ancien `>= 0` est remplacé) ; `version` jeton de concurrence |
| `credit_packs` (modifiée) | `id` uuid, `country_code` char(2), `credits` int, `price_minor` bigint, `position` smallint, **`is_on_sale` boolean** | 6 | **retire `code` et `is_featured`** ; CHECK `credits BETWEEN 1 AND 1000`, `price_minor > 0` ; UNIQUE `(country_code, id)` (cible de la FK) ; index non unique `(country_code, position)` (les positions sont renumérotées par l'agrégat) |
| `credit_pack_names` (nouvelle) | `pack_id` uuid, `language` text, `name` text | 3 | PK `(pack_id, language)`, FK `credit_packs` CASCADE, CHECK `language IN ('fr','en')`, CHECK longueur 1 à 40 |
| `payment_methods` (modifiée) | `country_code`, `method`, `provider`, `position`, **`is_open` boolean** | 5 | inchangées ; `is_open` NOT NULL DEFAULT true |

`is_on_sale` et `is_open` sont des **réglages** que l'admin bascule, pas un cycle de vie (aucune étape demandée puis confirmée par un tiers) ; leur historique est au journal. Voir T2.

**Migration `AdminPacksAndMethods`** (destructive, données copiées avant, comme `PaymentLaunches`) : crée `credit_pack_names` et y copie les noms des trois packs du seed (FR : Découverte, Standard, Pro ; EN : Discovery, Standard, Pro, à reprendre des fichiers i18n du front) ; `billing_countries.featured_pack_id` = le pack `is_featured` ; `is_on_sale = true` pour les packs existants ; `is_open = true` pour les moyens existants ; puis retire `code`, `is_featured` et leurs index (`ux_credit_packs_country_code`, `ux_credit_packs_featured`, `ux_credit_packs_country_position` remplacé par l'index non unique). Le `Down` recrée les colonnes depuis les noms EN en minuscules et `featured_pack_id`. Voir T1.

### Contrat

Toutes : politique `Admin`, limiteur `admin-user`, erreurs communes 400, 401, 404, 409 `CONCURRENCY_CONFLICT`.

| Route | Requête | Réponse | Commande |
|---|---|---|---|
| `GET /admin/countries/{countryCode}/credit-packs` | | 200 `{ currency, version, featuredPackId, packs: [{ id, nameFr, nameEn, credits, priceMinor, position, isOnSale }] }` | query Admin (SQL, trois tables) |
| `POST /admin/countries/{countryCode}/credit-packs` | `id` (UUID v7 du front), `nameFr`, `nameEn` (1 à 40), `credits`, `priceMinor` (int64 > 0), `version` | 201 + `Location`, `{ id, version }` ; rejeu identique : 201, même corps ; même id, autre contenu : 409 | `AddCreditPack` (Billing) |
| `PUT /admin/countries/{countryCode}/credit-packs/{packId}` | `nameFr`, `nameEn`, `credits`, `priceMinor`, `position` (≥ 1), `version` | 204 | `ReviseCreditPack` |
| `PUT /admin/countries/{countryCode}/featured-pack` | `packId` (nullable), `version` | 204 | `FeatureCreditPack` |
| `PUT /admin/countries/{countryCode}/credit-packs/{packId}/sale` | `onSale`, `confirmCloseTopUp`, `version` | 204 ; 422 `LAST_CREDIT_PACK_ON_SALE` | `SetCreditPackSale` |
| `GET /admin/countries/{countryCode}/payment-methods` | | 200 `{ version, methods: [{ method, provider, position, isOpen }] }` | query Admin (SQL, deux tables) |
| `PUT /admin/countries/{countryCode}/payment-methods/{method}` | `isOpen`, `confirmCloseTopUp`, `version` | 204 ; 404 `PAYMENT_METHOD_NOT_FOUND` ; 422 `LAST_PAYMENT_METHOD_OPEN` | `SetPaymentMethodOpen` |

UC-077 R3 (aperçu avec le prix par crédit) : calcul du front (fonction pure de `models/`), aucune route.

## UC-081 : réglages d'un pays

Trois réglages, trois propriétaires, trois routes (une transaction chacune) :

| Route | Requête | Agrégat, méthode | Erreurs |
|---|---|---|---|
| `PUT /admin/countries/{countryCode}/welcome-bonus` | `credits`, `version` (celle de `BillingCountry`) | `BillingCountry.SetWelcomeBonus` | 422 `WELCOME_BONUS_OUT_OF_RANGE` |
| `PUT /admin/countries/{countryCode}/default-language` | `language` (`fr`, `en`), `version` (celle de `Country`) | `Country.ChangeDefaultLanguage(language, actorId, now)` (Identity), événement `CountryDefaultLanguageChanged` | 400 |
| `PUT /admin/currencies/{currency}/usd-rate` | `minorPerUsd` (int64, 1 à 1 000 000 000), `version` | `UsdExchangeRate.Set(...)` (Billing), événement `UsdExchangeRateSet` ; Q13 | 422 `USD_RATE_OUT_OF_RANGE` |

`GET /admin/countries` : 200 `{ countries: [{ code, isActive, defaultLanguage, languageVersion, currency, welcomeBonusCredits, billingVersion, minorPerUsd, rateVersion }] }` (SQL : `countries`, `billing_countries`, `usd_exchange_rates`). La devise n'a aucune route (UC-081 R1, S3). `Country` devient un agrégat (`Aggregate`, clé `CM`) ; le reste de son comportement est inchangé.

| Table | Colonnes (type) | Nombre | Clés, contraintes |
|---|---|---|---|
| `countries` (modifiée) | les 6 actuelles + **`version` int** | 7 | DEFAULT 0 pour les lignes du seed |
| `usd_exchange_rates` (nouvelle) | `currency` char(3), `minor_per_usd` bigint, `set_at` timestamptz, `version` int | 4 | PK `currency`, CHECK `^[A-Z]{3}$`, CHECK `minor_per_usd > 0` ; seed : voir T7 |

Le taux est rangé par **devise** et non par pays : un revenu en XAF se convertit par le taux du XAF, quel que soit le pays. Il se règle depuis l'écran du pays (sa devise).

## UC-082 : enregistrer le coût de chaque appel IA

### Ce qui change dans les adapters

Les trois adapters (`ChatClientCvAssistant`, `ChatClientJobOfferReader`, `GeminiPhotoRetoucher`) et leurs doubles scénarisés signalent **chaque appel** au port `IAiCallLog` (`Application/Ai/Ports`) une fois son issue connue :

| Issue (`outcome`) | Quand |
|---|---|
| `succeeded` | sortie lue et validée |
| `output_rejected` | sortie hors schéma ou invalide (R7 : `Parse`, `Valid`) |
| `fabrication_rejected` | refusée par le contrôle anti-invention dans l'adapter (`CvFacts.InventsFacts`, `AddsNumbers`) |
| `provider_failed` | panne ou refus du fournisseur (`AiUnavailable`) |

Rapport : `action` (`cv.rewrite`, `cv.transcribe`, `cv.read`, `cv.compose`, `cv.improve`, `cv.tailor`, `cv.letter`, `offer.read`, `photo.retouch`), `model` (`response.ModelId`, sinon le modèle configuré ; `scripted` pour le double), `promptVersion`, jetons lus et écrits (nullables, R7), `outcome`.

Le compte et la tâche viennent d'un `AiCallContext` scoped (`Application/Ai`) : `AiJobRunner` y pose `(job.UserId, job.Id)` dans chaque portée de tentative ; dans une requête HTTP (reformulation, transcription), il prend `ICurrentUser.UserId` sans tâche. Une nouvelle tentative est un second rapport (R3). Une lecture servie par le cache (R12) n'appelle pas l'IA, donc ne rapporte rien (R6).

`DispatchingAiCallLog` (`Infrastructure/Ai`) envoie `RecordAiCallCommand` dans **une portée et une transaction à lui**, pour que le coût reste même si la tâche échoue ensuite ; une panne d'enregistrement est journalisée (erreur), jamais propagée : elle ne doit pas faire refaire l'appel IA, donc payer deux fois.

### Agrégat et calcul

`AiCall` (`Domain/Ai`), insertion seule. `RecordAiCall` (Ai) lit le pays et la langue du compte par `GetMeQuery` (Identity) et le tarif du modèle en vigueur à la date de l'appel (`IAiModelPrices`, R4). `AiCost.Compute(inputTokens?, outputTokens?, price?)` (VO pur) : jetons × tarif par million, arrondi au micro-dollar supérieur ; jetons ou tarif inconnus : **`null`**, jamais 0 (R7). Le coût est écrit une fois et ne se recalcule jamais (R4).

### Tables

| Table | Colonnes (type) | Nombre | Clés, contraintes, index |
|---|---|---|---|
| `ai_calls` | `id` uuid, `user_id` uuid NULL, `job_id` uuid NULL, `country_code` char(2), `ui_language` text, `action` text, `called_at` timestamptz | 7 | PK `id` (backend) ; FK `users` **ON DELETE SET NULL** (R5 : l'appel reste, sans lien avec une personne) ; pas de FK sur `job_id` (la tâche part avec le compte) ; CHECK `action`, `ui_language` ; index `(called_at)` |
| `ai_call_results` | `call_id` uuid, `model` text, `prompt_version` text, `outcome` text, `input_tokens` int NULL, `output_tokens` int NULL, `cost_usd_micros` bigint NULL | 7 | PK `call_id` FK `ai_calls` CASCADE ; CHECK `outcome` ; CHECK `cost_usd_micros IS NULL OR cost_usd_micros >= 0` |
| `ai_model_prices` | `id` uuid, `model` text, `valid_from` timestamptz, `input_usd_micros_per_mtok` bigint, `output_usd_micros_per_mtok` bigint | 5 | UNIQUE `(model, valid_from)` ; un nouveau tarif est une nouvelle ligne ; seed par migration (T5) |

`job_id` regroupe les appels d'une même action (R3) : le coût moyen « par CV » divise par le nombre d'actions distinctes (`COALESCE(job_id, id)`), pas par le nombre d'appels. `user_id` nullable : exception à la règle « `user_id` sur chaque table » à noter dans `docs/domains.md`.

## UC-083 : tableau des coûts IA

`GET /api/v1/admin/ai-costs?from=&to=&groupBy=` : `from`, `to` en `DateTimeOffset` (le front envoie le début de jour local), 366 jours au plus (400 sinon) ; `groupBy` dans la liste blanche `action`, `model`, `prompt_version`, `country`, `language` (R1).

- `Response` 200 : `{ rows: [{ key, calls, actions, knownCostUsdMicros, unknownCostCalls, failedCalls }], totals: {...}, revenue: [{ currency, amountMinor, minorPerUsd }], costToRevenueRatio }`.
- `knownCostUsdMicros` ne compte que les coûts connus ; `unknownCostCalls` à part (R3) ; « coût moyen par action » = `knownCostUsdMicros` / actions ayant un coût connu (calcul du front) ; taux d'échec = appels dont l'issue n'est pas `succeeded` / appels.
- Revenu (R2) : paiements confirmés dans la période (`payment_completed_steps` `outcome = 'confirmed'`, `completed_at` dans la période, montant et devise de `payments`), par devise. Ratio = coût USD / somme des revenus convertis par `usd_exchange_rates` ; une devise sans taux rend `costToRevenueRatio = null` (le front montre coût et revenu côte à côte).
- Aucun compte nommé (R4). Période sans appel : `rows` vide (S4).
- SQL pur (`ai_calls`, `ai_call_results`, `payments`, `payment_completed_steps`, `usd_exchange_rates`). Index : `ai_calls (called_at)` ; `payment_completed_steps (completed_at) WHERE outcome = 'confirmed'` à ajouter si `query-perf` le mesure utile.

## UC-084 : version active d'un prompt

- **Catalogue livré** : chaque module d'infrastructure enregistre ses familles de prompts (`IPromptFamily` : nom, versions livrées, texte par version) ; aujourd'hui `cv-assistant` (v2), `job-offer-reader` (v1), `photo-retouch` (v1). `IPromptCatalog` (Ai) les rassemble sans dépendre de `Infrastructure/Cv` ni `Infrastructure/JobOffers`.
- **Agrégat** `ActivePromptVersion` (`Domain/Ai`, clé : la famille) : `Activate(versionName, deliveredVersions, actorId, now)` ; R2 seules les versions livrées : `PROMPT_VERSION_UNKNOWN` (422) ; déjà active : rien. Événement `PromptVersionActivated`.
- **Lecture par les adapters** : `IActivePromptVersions.For(family)` (port Ai), une lecture par portée DI. R3 : `AiJobRunner` lit les versions actives **une fois au début de la tâche** et les fixe pour ses deux tentatives (T4). R4 : le contrôle de schéma et l'anti-invention sont dans le code des adapters, hors du texte du prompt, donc actifs quelle que soit la version.

| Table | Colonnes (type) | Nombre | Clés, contraintes |
|---|---|---|---|
| `active_prompt_versions` | `prompt` text, `active_version` text, `activated_at` timestamptz, `version` int | 4 | PK `prompt` ; seed : les trois familles à leur version actuelle |

| Route | Requête | Réponse |
|---|---|---|
| `GET /admin/prompts` | | 200 `{ prompts: [{ prompt, activeVersion, version, versions: [{ name, calls, knownCostUsdMicros, actions, failedCalls }] }] }` ; statistiques des 30 derniers jours (R5), SQL sur `active_prompt_versions`, `ai_calls`, `ai_call_results` + catalogue |
| `PUT /admin/prompts/{prompt}/active-version` | `activeVersion`, `version` | 204 ; 404 famille inconnue ; 422 `PROMPT_VERSION_UNKNOWN` |

## UC-085 : indicateurs de la bêta

`GET /api/v1/admin/beta-metrics?from=&to=&countryCode=&language=` : mêmes bornes de période qu'UC-083 ; `language` = langue de l'interface du compte (décision des écrans).

| Indicateur (R1) | Calcul proposé (T10) | Tables |
|---|---|---|
| Activation | comptes inscrits dans la période qui ont un CV global / inscrits dans la période | `user_registrations`, `users`, `global_cvs` |
| Conversion | inscrits dans la période avec au moins un paiement confirmé / inscrits | + `payments`, `payment_completed_steps` |
| Réachat | payeurs dont le 1er paiement confirmé est dans la période et qui en ont un 2e dans les 60 jours / ces payeurs | `payments`, `payment_completed_steps` |
| CV adaptés par payeur et par mois | CV adaptés créés dans la période par des payeurs / payeurs / mois de la période | `tailored_cvs`, paiements |
| Échec de lecture de lien | tâches `offer.read` d'offres `source = link` échouées / terminées, dans la période | `ai_jobs`, `ai_job_completed_steps`, `job_offers` |
| Coût IA / revenu | comme UC-083 | comme UC-083 |

`Response` : `{ metrics: [{ code, numerator, denominator, value, target, measured }] }` ; `target` vient de la constante `BetaMetricTargets` (valeurs du PRD §13, « à valider », R2) ; `satisfaction` et `time_to_first_pdf` rendus `measured: false` (R3, Q15). Nombres agrégés seulement (R4). SQL pur, une requête par indicateur ; les comptes supprimés ne comptent plus (leurs lignes sont parties avec eux). Index : `query-perf` mesure ; probablement `user_registrations (terms_accepted_at)`.

## Autorisation, limites, CSRF (toutes les routes admin)

- Groupe `api.MapGroup("/admin").RequireAuthorization("Admin").RequireRateLimiting("admin-user")` : 120 requêtes par minute et par admin ; `admin-search` en plus sur la recherche.
- Écritures : l'en-tête `X-CvIa-Request` de `CsrfHeaderMiddleware` s'applique déjà à tout POST et PUT sous `/api`.
- L'acteur (`actorId`) vient toujours d'`ICurrentUser`, jamais du corps.
- OpenAPI : `WithTags("Admin")`, `WithName`, `WithSummary`, `Produces*` sur chaque route ; un appel par route dans `CvIa.Api.http`.

## Événements

| Fait | Genre | Émis par | Abonné |
|---|---|---|---|
| `AdminRoleGranted`, `AdminRoleRevoked`, `CountryDefaultLanguageChanged` | `IDomainEvent` + `IAdministrativeAction` | `User`, `Country` (Identity) | `WhenAdministrativeActionTaken` (Admin), qui envoie `RecordAdminAction`, même transaction |
| `CreditsAdjusted`, `CreditPackAdded`, `CreditPackRevised`, `CreditPackFeatured`, `CreditPackPutOnSale`, `CreditPackWithdrawn`, `PaymentMethodOpened`, `PaymentMethodClosed`, `WelcomeBonusSet`, `UsdExchangeRateSet` | idem | `CreditAccount`, `BillingCountry`, `UsdExchangeRate` (Billing) | idem |
| `PromptVersionActivated` | idem | `ActivePromptVersion` (Ai) | idem |

Aucun événement d'intégration. `support_view.opened` est écrit directement par la commande d'Admin (son propre agrégat). Chaque événement porte `ActorId`, la cible, les changements et `OccurredAt` ; aucun numéro, e-mail ni contenu de CV. À documenter dans `docs/events.md`, avec la mention « même transaction (RC3) ».

## Sécurité

| Surface | Risque | Ce que fait la conception |
|---|---|---|
| Escalade de privilège | un candidat devient admin | aucune route n'accorde le rôle (R1) ; seule la commande d'exploitation sur le serveur ; le rôle n'est jamais dans le JWT, il est relu en base à chaque requête, et tout claim `cvia_admin` reçu est retiré ; numéro vérifié exigé (R2) |
| Révocation | un admin retiré garde l'accès | `GetAccountAccess` à chaque requête : le retrait ou la suppression valent dès la demande suivante (RC2), même avec un jeton de 15 minutes |
| Découverte de l'espace | un candidat sonde `/admin` | 404 identique à une route inconnue (RC1) ; 401 seulement sans session |
| IDOR entre comptes | l'admin agit sur un compte | légitime pour un admin, toujours derrière la politique ; un compte cible inconnu donne 404 ; aucune donnée de contenu exposée (UC-075 R2) ; ouverture de fiche journalisée (Q8) |
| Données personnelles | journal, logs, URL | journal en identifiants seulement, sans FK vers `users` (survit à la purge sans donnée personnelle) ; numéro et e-mail cherchés en POST, jamais dans une URL ; réponses de recherche et de fiche sans numéro ni e-mail ; le dispatcher ne journalise pas le contenu des commandes ; le commentaire libre d'une correction peut contenir une donnée personnelle (T9) |
| Montant de correction | vider ou gonfler un compte | bornes -100 à +100 (R4), solde jamais négatif (CHECK + verrou optimiste), pas sur son propre compte (R6), journal obligatoire, `Idempotency-Key` unique par admin |
| Rejeu | double correction, double création | `Idempotency-Key` (correction), id du front (pack), idempotence par valeur (réglages) ; journal en insertion seule, trigger anti-modification |
| CSRF | un site tiers fait agir un admin | en-tête `X-CvIa-Request` exigé sur toute écriture, CORS en liste blanche, cookies `SameSite` |
| Prix | prix modifié pendant un paiement | prix et crédits figés à la création du paiement (UC-023) ; un pack hors vente ou un moyen fermé ne peut plus démarrer de paiement |
| Prompts | injection par l'admin | aucun texte saisi (Q12) : seulement des versions livrées et testées ; R5 et R7 dans le code, hors du prompt |
| Déni de service | lectures lourdes (coûts, indicateurs) | période bornée à 366 jours, limiteur `admin-user`, SQL relu par `query-perf` |
| Commande d'exploitation | numéro dans l'historique du shell | accepte `--user <uuid>` ; la sortie n'affiche jamais le numéro |

`backend-security` passe sur chaque lot (périmètre critique dans tous les modes).

## Pas d'écriture (ordre de livraison)

Chaque lot est livrable seul (tests verts, migration, seed, `.http`), dans cet ordre.

| Lot | Contenu | Migration | Tests attendus |
|---|---|---|---|
| 0 | `Aggregate` (base), sans changement de comportement | aucune | suite existante verte |
| 1 | UC-070 à UC-073 : abonnés synchrones dans le dispatcher ; `IAdministrativeAction` ; `AdminAuditEntry` + repository ; `user_admin_roles` ; `User.GrantAdminRole` / `RevokeAdminRole` ; commande d'exploitation ; `GetAccountAccess` + claim ; politique `Admin` + 404 ; `isAdmin` dans `/me` ; limiteur `admin-user` | `AdminRolesAndAudit` | unit : R2, R3, R4 de UC-070, R3 de UC-071 ; unit dispatcher : abonné appelé dans la transaction, échec de l'abonné = rien d'écrit (RC3) ; E2E : candidat : 404 sur `/admin/...` (RC1), anonyme : 401, rôle retiré : 404 à la requête suivante (RC2), compte supprimé : 401 ; intégration : `UPDATE` sur le journal refusé (trigger) ; architecture : `DatabaseModelRules` |
| 2 | UC-086 : liste du journal | aucune | E2E : ordre décroissant, filtre par action, pages |
| 3 | UC-074, UC-075 : recherche, fiche (POST + journal) | aucune | E2E : S1 à S4 d'UC-074, S1 à S3 d'UC-075, ligne `support_view.opened` écrite, aucune donnée de contenu dans la réponse |
| 4 | UC-076 : `CreditAccount.Adjust`, `credit_adjustments`, nature `adjustment`, expiration du geste commercial | `CreditAdjustments` | unit : R3, R4 (0, 100, 101), R5, R6, R7, S9 ; E2E : S1, S2, S8 (rejeu de la clé), candidat voit `adjustment` sans commentaire (R8), journal |
| 5 | UC-077 à UC-079 : `BillingCountry`, packs, noms FR/EN, mise en vente ; `GetMyCreditPacks` en SQL et par nom ; `FindPack` en vente seulement | `AdminPacksAndMethods` (packs + moyens) | unit : bornes, aperçu sans objet, R3 mise en avant, R3 dernier pack, positions, idempotence par valeur, version périmée ; E2E : S1 à S4 d'UC-077 et UC-078, S1 à S3 d'UC-079 ; front UC-022 adapté (nom) |
| 6 | UC-080, UC-081 : moyens ouverts/fermés, crédits de bienvenue, langue par défaut, taux USD | `CountrySettings` (`countries.version`, `usd_exchange_rates`) | unit : R3 d'UC-080, R1 à R3 d'UC-081 ; E2E : S1 à S3 d'UC-080, S1 et S2 d'UC-081, nouveau compte reçoit le nouveau montant |
| 7 | UC-082 : `IAiCallLog`, `AiCallContext`, `AiCall`, `AiCost`, tarifs ; branchement des trois adapters et des doubles | `AiCalls` | unit : `AiCost` (inconnu jamais 0, R7 ; tarif du jour, R4) ; E2E (fake IA) : S1 à S5, appel gardé quand la tâche échoue, `user_id` mis à null à la purge (R5) |
| 8 | UC-083 : tableau des coûts | aucune (index selon `query-perf`) | E2E : S1 à S4, ratio sans taux = null |
| 9 | UC-085 : indicateurs | aucune (index selon `query-perf`) | E2E : S1 à S3, cohorte vide |
| 10 | UC-084 : catalogue des prompts, `active_prompt_versions`, lecture par les adapters, version fixée par tâche | `ActivePromptVersions` | unit : R2 ; E2E : S1 (tâche en cours finit avec sa version), S3 |

Chaque lot : `query-perf` pour ses lectures, `backend-security` avant clôture (mode light : pas de `backend-reviewer`).

**Données de démo** :

- Compte admin de démo : en Development, se connecter par OTP avec un numéro de démo (code reçu dans l'outil SMTP local), puis `dotnet run --project src/CvIa.Api -- admin grant-role --phone <numéro>` ; documenté dans `CvIa.Api.http` et `docs/checklists.md`. Un compte Google de démo (`fake-google-demo`) n'a pas de numéro : refusé (R2).
- Coûts IA d'exemple : une ligne de tarif pour le modèle `scripted` (le double utilisé en Development et Test, jamais en production) dans le seed d'`ai_model_prices` : chaque usage local de l'assistant produit des coûts visibles dans A07.
- Taux du XAF : voir T7.
- Le journal se remplit par l'usage de la démo.

## Changements proposés aux autres documents (à faire à la clôture de chaque lot)

- `docs/domains.md` : ligne `Admin` (commandes `OpenSupportAccountView`, `RecordAdminAction` ; queries de lecture) ; commandes ajoutées à `Identity`, `Billing`, `Ai` ; exceptions : (1) lecteurs d'`Admin` en SQL sur les tables des autres modules, sans filtre `user_id` ; (2) `admin_audit_entries`, `admin_audit_changes`, `usd_exchange_rates`, `ai_model_prices`, `active_prompt_versions` sans `user_id` ; `ai_calls.user_id` nullable (SET NULL) ; (3) commande d'exploitation hors HTTP dans `Program.cs` ; (4) premier abonné synchrone (RC3) ; (5) `is_on_sale`, `is_open` comme réglages si T2 est acceptée.
- `docs/events.md` : les événements ci-dessus.
- `docs/glossaire.md` : confirmer `Admin` (claim `cvia_admin`), `Operator` (commande d'exploitation), `AdminAuditEntry`, `SupportAccountView`, `CreditAdjustment` (nature `adjustment`), `CreditPack.OnSale` (`is_on_sale`), `AiCall`, `AiCost` (`cost_usd_micros`), `PromptVersion`, `BetaMetrics` ; ajouter `BillingCountry`, `UsdExchangeRate` (`minor_per_usd`), `AiModelPrice`, `ActivePromptVersion`, `PromptFamily`, `IAdministrativeAction` ; retirer « code stable `discovery`… » de `CreditPack` (Q9).
- `docs/migrations-history.md` : une ligne par migration.

## Questions techniques

| # | Question | Recommandation | Réponse du user |
|---|---|---|---|
| T1 | `credit_packs` a déjà 7 colonnes. Pour les noms FR/EN (Q9), la mise en vente et la version, je retire `code` et `is_featured` (copiés avant dans `credit_pack_names` et `billing_countries.featured_pack_id`) dans **une seule** migration, alors que la règle demande deux temps pour une migration destructive. | Une seule migration : aucune donnée de production à ce jour (bêta non lancée), précédent `PaymentLaunches`, `Down` écrit. Le front de UC-022 change dans le même lot. | Validé par le user (2026-12-23) : en un seul temps |
| T2 | « En vente » (pack) et « ouvert » (moyen de paiement) : colonnes booléennes, ou tables d'intentions et d'étapes ? | Booléens : ce sont des réglages basculés par l'admin, sans tiers ni étape à confirmer ; l'historique est au journal. Exception à noter. | Recommandation retenue (2026-12-23) |
| T3 | Les packs, les moyens de paiement et les crédits de bienvenue d'un pays partagent **une version** (agrégat `BillingCountry`). Deux admins qui modifient deux packs différents du même pays : le second est refusé (« modifié entre-temps »). | Accepter : c'est ce qui garantit « un seul pack mis en avant », « dernier pack en vente » et « dernier moyen ouvert » sans course ; 1 à 3 admins en bêta. | Recommandation retenue (2026-12-23) |
| T4 | UC-084 R3 : la version se fixe au **début de l'exécution** de la tâche (pas à sa demande, `ai_jobs` est à 7 colonnes). Une tâche encore en file d'attente au moment du changement (quelques secondes) prend la nouvelle version. | Accepter. | Recommandation retenue (2026-12-23) |
| T5 | Tarifs des modèles (`gemini-3.5-flash-lite`, `gemini-3.1-flash-image`) : valeurs en USD par million de jetons lus et écrits ? Ils se mettent à jour par migration (pas d'écran admin dans A01 à A10). | Me donner les tarifs en vigueur ; sans tarif, les appels restent « coût inconnu ». | Décidé par le user (2026-12-23) : plus tard ; les appels restent « coût inconnu » jusqu'à l'ajout d'un tarif |
| T6 | Un retrait de crédits (UC-076) : quelle part du solde part d'abord ? | Les crédits achetés d'abord, les offerts seulement au-delà (le retrait répare surtout un achat ou un geste en trop ; les offerts expirent d'eux-mêmes). | Recommandation retenue (2026-12-23) |
| T7 | Taux USD (Q13) : rangé par devise (`XAF`), réglé depuis l'écran du pays (A06) ? Valeur de départ ? | Oui, A06 ; seed `XAF = 600` (à régler par l'admin), pour que le ratio s'affiche dès la démo. | Recommandation retenue (2026-12-23) |
| T8 | Recherche par e-mail (UC-074) : seulement les adresses vérifiées ? | Oui : une adresse en attente n'est pas prouvée et peut appartenir à plusieurs comptes. | Recommandation retenue (2026-12-23) |
| T9 | Le commentaire libre d'une correction (10 à 500 caractères) peut contenir un numéro ou un nom, ce qu'UC-073 R3 interdit au journal. Faut-il refuser un commentaire qui contient une suite de 8 chiffres ou plus ? | Oui (`CREDIT_ADJUSTMENT_COMMENT_PERSONAL_DATA`, 422), plus une aide sous le champ ; les noms ne sont pas détectables, l'aide le rappelle. | Recommandation retenue (2026-12-23) |
| T10 | Définitions des indicateurs (tableau UC-085) : cohortes par date d'inscription, réachat à 60 jours après le 1er paiement, échec de lien sur les tâches terminées. | Valider ces définitions. | Validé par le user (2026-12-23) |
| T11 | Un candidat qui paie un pack retiré entre-temps (écran resté ouvert) : nouveau code `CREDIT_PACK_UNAVAILABLE` (422, « ce pack n'est plus proposé ») plutôt que 404. | Oui, comme `PAYMENT_METHOD_UNAVAILABLE`. | Recommandation retenue (2026-12-23) |
| T12 | Le journal (A10) affiche l'admin par son identifiant (aucun nom n'est stocké ; « Vous » pour soi, « Exploitant » si vide). UC-086 R1 cite aussi les filtres par période, admin et compte, mais l'écran validé ne filtre que par action. | Identifiant court ; API filtrée par action seulement (rien pour plus tard). UC-084 : à livrer en dernier, il ne prend son sens qu'avec une 2e version d'un prompt (une seule par famille aujourd'hui, `cv-assistant/v1` n'existe plus dans le code). | Recommandation retenue (2026-12-23) |
