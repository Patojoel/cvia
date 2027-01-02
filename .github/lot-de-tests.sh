#!/usr/bin/env bash
# Un lot des tests d'intégration, pour les répartir entre plusieurs machines : catalogue | base | autres | http1 à http4.
# « autres » prend tout ce que les lots nommés ne prennent pas : un nouveau dossier de tests n'est jamais oublié.
set -euo pipefail
cd "$(dirname "$0")/../backend"
projet=tests/CvIa.IntegrationTests
espace=CvIa.IntegrationTests
filtres=()
case "$1" in
  catalogue) filtres=(--filter-namespace "$espace.JobCatalog" --filter-namespace "$espace.JobAlerts") ;;
  base) filtres=(--filter-namespace "$espace.Persistence") ;;
  autres) for nom in Http JobCatalog JobAlerts Persistence; do filtres+=(--filter-not-namespace "$espace.$nom"); done ;;
  http[1-4])
    reste=$((${1#http} % 4))
    while read -r classe; do filtres+=(--filter-class "$espace.Http.$classe"); done < <(
      grep -lE '\[(Fact|Theory)' -r "$projet/Http" --include='*.cs' | xargs grep -hoE '^public sealed (partial )?class [A-Za-z0-9_]+' \
        | awk '{print $NF}' | sort -u | awk -v r="$reste" 'NR%4==r')
    ;;
  *) echo "Lot inconnu : $1"; exit 2 ;;
esac
dotnet test --project "$projet" -c Release "${filtres[@]}"
