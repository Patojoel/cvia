#!/usr/bin/env bash
# Met en ligne une version de main : sauvegarde, images, tables, démarrage, contrôle. En cas d'échec, remet la version d'avant.
# Lancé par le pipeline GitHub, dont la clé SSH ne peut rien faire d'autre, ou à la main :
#   livraison.sh <commit complet>            une version plus récente que celle en ligne
#   livraison.sh <commit complet> --retour   une version plus ancienne ; le pipeline ne peut pas le demander
set -euo pipefail

projet=/opt/makecvjob
journal=/var/log/makecvjob-livraison.log

# Le journal du pipeline est public : il ne reçoit que ces phrases. Le reste, erreurs comprises, va dans le journal du serveur.
dire() {
  echo "$*"
  echo "$*" >&3 2> /dev/null || true
}

refuser() {
  dire "Refusé : $1"
  exit 2
}

noter_version() { sed -i "s/^CVIA_VERSION=.*/CVIA_VERSION=$1/" .env; }

# Attend qu'un service soit en bonne santé, 3 minutes au plus.
attendre() {
  local essai etat
  for essai in $(seq 1 60); do
    etat="$(docker inspect -f '{{.State.Health.Status}}' "$(docker compose ps -q "$1")" 2> /dev/null || true)"
    case "$etat" in
      healthy) return 0 ;;
      unhealthy) return 1 ;;
    esac
    sleep 3
  done
  return 1
}

demarrer() {
  noter_version "$1"
  docker compose pull --quiet || return 1
  docker compose up -d --no-build --quiet-pull --remove-orphans || return 1
  attendre api && return 0
  docker compose logs --tail 50 api
  return 1
}

sauvegarder() {
  docker compose up -d --no-build --quiet-pull postgres && attendre postgres && ./sauvegarde.sh
}

# Garde la version en ligne et celle d'avant, pour revenir en arrière sans rien télécharger. Ne touche qu'à nos images.
nettoyer() {
  docker images --format '{{.Repository}}:{{.Tag}}' | grep '^ghcr.io/patojoel/makecvjob-' | grep -v -e ":$1$" -e ":${2:-aucune}$" \
    | xargs -r docker rmi || true
}

# Tout est dans une fonction : bash l'a lue en entier avant que « git checkout » ne change ce fichier.
principal() {
  local version="${1:-}" retour="${2:-}" avant
  # Root seul lit le journal. Les fichiers du projet, eux, restent lisibles par les conteneurs.
  (umask 077; : >> "$journal")
  exec 3>&1 >> "$journal" 2>&1 < /dev/null
  # Le pipeline peut couper la connexion : la livraison, ou le retour en arrière, va quand même au bout.
  trap '' HUP PIPE
  echo "=== $(date '+%F %T') livraison demandée"

  [[ "$version" =~ ^[0-9a-f]{40}$ ]] || refuser "il faut un commit complet (40 caractères)."
  exec 9> /var/lock/makecvjob-livraison.lock
  flock -n 9 || refuser "une livraison est déjà en cours."

  cd "$projet"
  git fetch --quiet origin main || refuser "le dépôt ne répond pas."
  git merge-base --is-ancestor "$version" origin/main || refuser "ce commit n'est pas dans main."

  cd deploy
  avant="$(sed -n 's/^CVIA_VERSION=//p' .env)"
  if [ -n "$avant" ]; then
    if [ "$avant" = "$version" ] && attendre api; then
      dire "Déjà en ligne : $version"
      exit 0
    fi
    [ "$retour" = --retour ] || git merge-base --is-ancestor "$avant" "$version" \
      || refuser "version plus ancienne que celle en ligne. Sur le serveur, ajouter --retour."
    sauvegarder || refuser "la base n'a pas pu être sauvegardée. Rien n'a changé."
  fi

  git checkout --quiet --detach "$version"
  if demarrer "$version"; then
    docker compose run --rm -T api catalog seed-trades || dire "Attention : la liste des métiers n'a pas été relue."
    nettoyer "$version" "$avant"
    dire "En ligne : $version"
    exit 0
  fi

  if [ -z "$avant" ] || [ "$avant" = "$version" ]; then
    noter_version "$avant"
    dire "Échec, sans version d'avant à remettre. Détail dans $journal, sur le serveur."
    exit 1
  fi

  dire "Échec : retour à $avant. Les changements de tables déjà passés restent. Détail dans $journal, sur le serveur."
  git checkout --quiet --detach "$avant"
  if demarrer "$avant"; then dire "La version d'avant est de nouveau en ligne."; else dire "La version d'avant ne démarre pas non plus : intervenir à la main."; fi
  exit 1
}

principal "$@"
