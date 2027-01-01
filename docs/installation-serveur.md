# Installer CV IA sur le serveur

Pour une personne qui a accès au serveur (Contabo, 6 vCPU, 12 Go de mémoire, 200 Go) et au domaine. Trois programmes tournent ensemble avec Docker : PostgreSQL (la base), l'API et le site. Le site reçoit toutes les visites en https et renvoie `/api` vers l'API. La base et l'API ne sont jamais joignables depuis Internet.

Les fichiers sont dans `deploy/`. Aucun secret n'est dans le dépôt : ils sont dans deux fichiers qui n'existent que sur le serveur.

## Avant de commencer

| Il faut | Pourquoi |
|---|---|
| Un nom de domaine | sans lui, pas de https, donc pas de connexion |
| WhatsApp approuvé par Meta et Google configuré | hors développement, l'API **refuse de démarrer** sans les deux (`docs/mise-en-service.md`) |
| Savoir ce qui tourne déjà sur le serveur | les ports 80 et 443 doivent être libres (voir la fin) |

## 1. Préparer le serveur (une seule fois)

Se connecter avec une clé SSH, pas un mot de passe, puis (Ubuntu ou Debian) :

```bash
ss -tlnp | grep -E ':(80|443) '        # rien ne doit s'afficher
df -h / && free -h                     # place et mémoire libres

curl -fsSL https://get.docker.com | sh # Docker et docker compose
timedatectl set-timezone Africa/Douala # la lecture de nuit va de 0 h à 5 h

ufw allow OpenSSH && ufw allow 80 && ufw allow 443 && ufw enable
```

Chez le fournisseur du domaine, créer un enregistrement `A` qui pointe vers l'adresse IP du serveur. Vérifier avec `dig +short votre-domaine`.

## 2. Copier le projet et remplir les secrets

```bash
git clone https://github.com/Patojoel/cvia.git /opt/cvia
cd /opt/cvia/deploy
cp env.exemple .env && cp api.env.exemple api.env
chmod 600 .env api.env
nano .env       # le domaine, l'e-mail du certificat, deux mots de passe
nano api.env    # les clés des services
```

- Mots de passe de la base : `openssl rand -hex 24`, deux fois.
- `Jwt__SigningKey` et `Identity__Secrets__HashingKey` : `openssl rand -base64 32`, deux valeurs différentes. **Garder une copie de la seconde hors du serveur** : perdue ou changée, plus aucun numéro de téléphone n'est reconnu.
- Remplacer avant l'ouverture les clés Brevo et Apify qui sont passées par la conversation.

## 3. Démarrer

```bash
cd /opt/cvia/deploy
docker compose up -d --build           # 5 à 15 minutes la première fois
docker compose ps -a                   # postgres, api et web « running », migrate « exited (0) »
docker compose logs --tail 50 api      # aucune erreur
curl -I https://votre-domaine          # 200
```

Puis charger la liste des métiers (635 métiers, 44 396 noms en français et en anglais), qui sert à trouver les offres proches d'un CV. À relancer sans risque à chaque mise à jour :

```bash
docker compose run --rm api catalog seed-trades
```

`migrate` crée ou met à jour les tables, puis donne ses droits au compte de l'API : ce compte ne peut ni changer le schéma, ni réécrire le journal d'administration. L'API n'attend que lui pour démarrer.

Si l'API s'arrête aussitôt, sa dernière ligne de journal nomme le réglage qui manque.

## 4. Déclarer la nouvelle adresse aux services

| Service | À faire |
|---|---|
| Google | ajouter `https://votre-domaine/api/v1/auth/google/callback` aux adresses de retour |
| Notch Pay | webhook `https://votre-domaine/api/v1/webhooks/payments/notchpay` |
| Brevo | ajouter l'adresse IP du serveur aux adresses autorisées, sinon aucun e-mail ne part |

## 5. Se donner le rôle d'administrateur

Se connecter une fois au site avec son numéro, puis :

```bash
docker compose run --rm api admin grant-role --phone +237XXXXXXXXX
```

## 6. Remplir la base d'offres

Dans l'espace admin, « Sources d'offres » :

1. importer la liste d'un pays (`offersexcel/`). Pour le Canada, importer le fichier **JSON d'abord**, puis le classeur : un second import n'écrase jamais un site déjà connu, et le JSON dit en plus comment lire chaque site ;
2. contrôler chaque site : son `robots.txt`, ses conditions d'utilisation, puis un essai de lecture ;
3. activer. Le site est lu dès la nuit suivante, entre 0 h et 5 h.

Un pays est prêt à partir de 5 sites actifs et 100 annonces ouvertes. En attendant, la recherche y passe par Apify, comme aujourd'hui. Regarder le rapport chaque matin de la première semaine avant d'annoncer la nouvelle recherche.

`JobCatalog__Contact` est écrit dans chaque demande faite aux sites : c'est par là qu'un site demande d'arrêter. Vide, aucun site n'est lu.

## 7. Sauvegarder

```bash
/opt/cvia/deploy/sauvegarde.sh         # essayer une fois à la main
crontab -e
# 30 5 * * * /opt/cvia/deploy/sauvegarde.sh >> /var/log/cvia-sauvegarde.log 2>&1
```

Chaque nuit à 5 h 30, après la lecture des sites. Les 14 derniers jours sont gardés dans `/var/backups/cvia`.

Ces copies sont **sur le même serveur** : elles ne protègent pas d'une panne du serveur. En copier une ailleurs au moins chaque semaine, par exemple depuis son ordinateur :

```bash
scp 'root@votre-serveur:/var/backups/cvia/cvia-2027-01-15-0530.dump' ~/Sauvegardes/
```

Remettre une sauvegarde (à essayer une fois avant l'ouverture) :

```bash
cd /opt/cvia/deploy
docker compose stop api
docker compose exec -T postgres pg_restore -U cvia -d cvia --clean --if-exists < /var/backups/cvia/FICHIER.dump
docker compose up -d
```

## 8. Mettre à jour

```bash
cd /opt/cvia && deploy/sauvegarde.sh && git pull
cd deploy && docker compose up -d --build
docker compose run --rm api catalog seed-trades
```

Le site s'arrête quelques secondes, le temps que la nouvelle API démarre. Avant une mise à jour qui change les tables, lire le SQL de la migration (`docs/migrations-history.md`).

Revenir en arrière : `git checkout` de la version d'avant, `docker compose up -d --build`, et la sauvegarde seulement si une migration avait changé les données.

## Un autre site tourne déjà sur le serveur

Les ports 80 et 443 ne peuvent servir qu'une fois. Garder alors le serveur web en place et lui faire renvoyer le domaine de CV IA vers le conteneur `web`, dont on change les ports publiés (`127.0.0.1:8088:80`). Dans ce cas, le certificat est géré par le serveur web existant : à régler ensemble selon ce qui est installé.

## Ce qui n'est pas encore fait

- Suivi des erreurs (Sentry) : une panne ne se voit que dans `docker compose logs api`.
- Une seule instance de l'API : les limites d'appels et les tâches de fond n'ont pas de verrou entre instances.
- `/health` interroge la base ; il n'est joignable que depuis le serveur.
