# Installer makebestcv.com sur le serveur

Pour une personne qui a accès au serveur (Contabo, Ubuntu 24.04, 6 cœurs, 11 Go de mémoire, 96 Go de disque) et au compte Cloudflare. Quatre programmes tournent ensemble avec Docker, dans `/opt/makecvjob` : PostgreSQL (la base), l'API, le site, et le **tunnel Cloudflare**.

```
visiteur ── https ── Cloudflare ── tunnel ── site (Caddy) ── /api ── API ── base
```

C'est le tunnel qui appelle Cloudflare : le serveur n'ouvre **aucun port web**, son adresse reste cachée, et Cloudflare s'occupe du certificat https. Seul SSH entre, par clé. Aucun secret n'est dans le dépôt : ils sont dans `deploy/.env` et `deploy/api.env`, qui n'existent que sur le serveur.

## 1. Préparer le serveur (fait le 2027-01-02)

Depuis son ordinateur, une clé SSH déjà acceptée par le serveur :

```bash
ssh makecvjob 'bash -s' < deploy/preparer-serveur.sh
```

Mots de passe refusés en SSH, pare-feu, mises à jour automatiques, 4 Go de mémoire de secours, heure du Cameroun, Docker. Peut être relancé. Si la clé est perdue, la console du site de Contabo reste le moyen d'entrer.

## 2. Créer le tunnel chez Cloudflare

Le domaine est déjà chez Cloudflare. Dans le tableau de bord :

1. DNS du domaine : supprimer les enregistrements `A`, `AAAA` et `CNAME` de `makebestcv.com` et de `www`, laissés par le vendeur. Le tunnel crée les siens.
2. Créer un tunnel nommé `makecvjob`, de type Cloudflared, et copier son **jeton** (la longue suite après `--token`). Le jeton est un secret.
3. Lui donner deux adresses publiques, `makebestcv.com` et `www.makebestcv.com`, service `http://web:80`.
4. SSL/TLS : « Always Use HTTPS » activé, version TLS minimale 1.2.

Ce que répond `https://makebestcv.com` avant le branchement du serveur : **530 (erreur 1033)**, le tunnel est connu et attend, c'est bon ; **522**, une ancienne ligne DNS envoie encore vers une adresse de serveur, à supprimer ; aucune réponse, l'adresse publique manque dans le tunnel. Une fois la règle Access en place, le site renvoie vers une page de connexion `cloudflareaccess.com`.

**Site fermé, avant l'ouverture** (Zero Trust, Access) : une application sur `makebestcv.com` qui n'autorise que les adresses e-mail choisies, et une seconde sur le seul chemin `/api/v1/webhooks/payments/notchpay` avec la règle « Bypass » pour tout le monde. Notch Pay ne peut pas se connecter ; ces messages sont protégés par leur signature. Garder « Normalize incoming URLs » activé (Rules, Settings), puis vérifier que cette adresse montre la page d'Access, pas une réponse de l'API :

```bash
curl -sI --path-as-is https://makebestcv.com/api/v1/webhooks/payments/notchpay/%2e%2e/%2e%2e/%2e%2e/countries
```

## 3. Copier le projet et remplir les secrets

```bash
git clone https://github.com/Patojoel/cvia.git /opt/makecvjob
/opt/makecvjob/deploy/saisir-cles.sh
```

Le script tire au hasard les clés internes, puis demande celles des services, sans les afficher. Entrée garde la valeur déjà là ; il se relance à tout moment, puis `docker compose up -d api` dans `deploy/`.

- **Garder une copie de `Identity__Secrets__HashingKey` hors du serveur** : perdue ou changée, plus aucun numéro de téléphone n'est reconnu.
- Brevo et Apify : de nouvelles clés, les anciennes sont passées par une conversation.
- Tant que Meta bloque, `Identity__Otp__Sender=Closed` : seul Google connecte (UC-111 R9).
- `CVIA_ENVIRONMENT=Staging` accepte les clés d'essai de Notch Pay. `Production` n'accepte que les vraies.

## 4. Mettre en ligne

Le pipeline GitHub (`.github/workflows/livraison.yml`) fait tout à chaque envoi sur `main` : tests, images rangées chez GitHub (`ghcr.io/patojoel/makecvjob-*`), **attente d'un accord**, puis `deploy/livraison.sh` sur le serveur. Ce script sauvegarde la base, prend les images, passe les tables, démarre et attend que l'API réponde. En cas d'échec, il remet la version d'avant.

Le dépôt est public, donc le journal du pipeline aussi : le serveur ne lui envoie que des phrases courtes. Le détail est dans `/var/log/makecvjob-livraison.log`, sur le serveur.

**Écrire sur `main` revient à commander le serveur.** À régler une fois, dans GitHub :

| Où | Quoi |
|---|---|
| son compte, Password and authentication | double authentification, avec une clé d'accès |
| Settings, Rules, règle sur `main` | « Block force pushes » et « Restrict deletions », sans personne dans « Bypass list » |
| Settings, Environments, `production` | « Required reviewers » : soi-même ; décocher « Allow administrators to bypass » ; branche `main` seulement |
| même environnement, **Environment secrets** (jamais « Repository secrets ») | `SERVEUR_CLE` (clé privée du pipeline), `SERVEUR_ADRESSE` (adresse IP), `SERVEUR_EMPREINTE` (ligne `known_hosts` du serveur) |
| Settings, Variables | `LIVRAISON` = `ouverte`, quand le serveur est prêt |
| Packages, après le premier passage | rendre publics `makecvjob-api`, `makecvjob-migrate` et `makecvjob-web` : ils ne contiennent aucun secret, et le serveur les prend sans compte |

Le compte `livraison` du serveur se crée avec la clé **publique** du pipeline : `deploy/compte-livraison.sh "ssh-ed25519 ..."`. Il n'a ni mot de passe, ni accès à Docker ; sa clé ne peut lancer que `livraison.sh`, qui refuse un commit absent de `main` ou plus ancien que celui en ligne.

À la main, depuis le serveur : `sudo /opt/makecvjob/deploy/livraison.sh <commit complet>`. Revenir en arrière : la même commande avec un ancien commit de `main`, suivi de `--retour`. Les tables, elles, ne reculent pas : si une migration a changé des données, remettre aussi la sauvegarde.

Vérifier :

```bash
cd /opt/makecvjob/deploy
docker compose ps -a                   # postgres, api, web et tunnel « running », migrate « exited (0) »
docker compose logs --tail 50 api      # aucune erreur
```

Si l'API s'arrête aussitôt, sa dernière ligne de journal nomme le réglage qui manque.

## 5. Déclarer la nouvelle adresse aux services

| Service | À faire |
|---|---|
| Google | origine `https://makebestcv.com`, adresse de retour `https://makebestcv.com/api/v1/auth/google/callback` |
| Notch Pay | webhook `https://makebestcv.com/api/v1/webhooks/payments/notchpay` |
| Brevo | vérifier le domaine (les enregistrements DNS se posent chez Cloudflare, sans le nuage orange), ajouter l'adresse IP du serveur aux adresses autorisées |

## 6. Se donner le rôle d'administrateur

Se connecter une fois au site, puis, tant que les comptes n'ont pas de numéro (WhatsApp fermé) :

```bash
cd /opt/makecvjob/deploy
docker compose exec postgres psql -U cvia -d cvia -c "SELECT id, created_at FROM users ORDER BY created_at DESC LIMIT 5"
docker compose run --rm api admin grant-role --user <id du compte>
```

Avec un numéro vérifié : `admin grant-role --phone +237XXXXXXXXX`.

## 7. Remplir la base d'offres

Dans l'espace admin, « Sources d'offres » :

1. importer la liste d'un pays (`offersexcel/`). Pour le Canada, importer le fichier **JSON d'abord**, puis le classeur : un second import n'écrase jamais un site déjà connu, et le JSON dit en plus comment lire chaque site ;
2. contrôler chaque site : son `robots.txt`, ses conditions d'utilisation, puis un essai de lecture ;
3. activer. Le site est lu dès la nuit suivante, entre 0 h et 5 h.

Un pays est prêt à partir de 5 sites actifs et 100 annonces ouvertes. En attendant, la recherche y passe par Apify, comme aujourd'hui. Regarder le rapport chaque matin de la première semaine avant d'annoncer la nouvelle recherche.

`JobCatalog__Contact` est écrit dans chaque demande faite aux sites : c'est par là qu'un site demande d'arrêter. Vide, aucun site n'est lu.

## 8. Sauvegarder

```bash
/opt/makecvjob/deploy/sauvegarde.sh         # essayer une fois à la main
crontab -e
# 30 5 * * * /opt/makecvjob/deploy/sauvegarde.sh >> /var/log/makecvjob-sauvegarde.log 2>&1
```

Chaque nuit à 5 h 30, après la lecture des sites. Les 14 derniers jours sont gardés dans `/var/backups/makecvjob`.

Ces copies sont **sur le même serveur** : elles ne protègent pas d'une panne du serveur. En copier une ailleurs au moins chaque semaine, par exemple depuis son ordinateur :

```bash
ssh makecvjob 'cat /var/backups/makecvjob/makecvjob-2027-01-15-0530.dump' | openssl enc -aes-256-cbc -pbkdf2 -out ~/Sauvegardes/makecvjob-2027-01-15.dump.chiffre
```

Ces copies contiennent des CV : toujours chiffrées, et effacées après 30 jours, le délai promis à un compte supprimé. Relire une copie : `openssl enc -d -aes-256-cbc -pbkdf2 -in FICHIER.dump.chiffre -out FICHIER.dump`.

Remettre une sauvegarde (à essayer une fois avant l'ouverture) :

```bash
cd /opt/makecvjob/deploy
docker compose stop api
docker compose exec -T postgres pg_restore -U cvia -d cvia --clean --if-exists < /var/backups/makecvjob/FICHIER.dump
docker compose up -d
```

## À l'ouverture au public

WhatsApp validé (ou la décision de faire sans), pages légales, vraies clés Notch Pay et `CVIA_ENVIRONMENT=Production`, base vidée des essais, règle Access retirée.

## Une fois par mois

Ubuntu se met à jour seul et redémarre vers 6 h quand il le faut. Docker, non : `apt update && apt upgrade` sur le serveur. La version du tunnel se relève dans `deploy/compose.yml` ; PostgreSQL 17 suit à chaque livraison.

## Ce qui n'est pas encore fait

- Suivi des erreurs (Sentry) : une panne ne se voit que dans `docker compose logs api`.
- Une seule instance de l'API : les limites d'appels et les tâches de fond n'ont pas de verrou entre instances.
- `/health` interroge la base ; il n'est joignable que depuis le serveur.
