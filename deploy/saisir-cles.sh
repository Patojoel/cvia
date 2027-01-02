#!/usr/bin/env bash
# Demande les clés des services et les range dans deploy/.env et deploy/api.env, sur le serveur seulement.
# Rien ne s'affiche, rien ne part ailleurs. Entrée sans rien écrire : la valeur déjà là ne change pas. Peut être relancé.
set -euo pipefail
umask 077
cd "$(dirname "$0")"
[ -f .env ] || cp env.exemple .env
[ -f api.env ] || cp api.env.exemple api.env
chmod 600 .env api.env
# Une coupure ne laisse aucune copie des clés derrière elle.
trap 'rm -f ./.cles.*' EXIT

lire() { sed -n "s/^$2=//p" "$1" | sed "s/^'\(.*\)'\$/\1/"; }

# Entre apostrophes dans api.env : Docker remplacerait sinon ce qui suit un « $ ».
ecrire() {
  local fichier="$1" nom="$2" valeur="$3" copie
  # Un fichier plus ancien que le modèle peut ne pas connaître cette clé.
  grep -q "^$nom=" "$fichier" || printf '\n%s=\n' "$nom" >> "$fichier"
  copie="$(mktemp ./.cles.XXXXXX)"
  while IFS= read -r ligne || [ -n "$ligne" ]; do
    if [ "${ligne%%=*}" = "$nom" ]; then
      if [ "$fichier" = .env ]; then printf '%s=%s\n' "$nom" "$valeur"; else printf "%s='%s'\n" "$nom" "$valeur"; fi
    else
      printf '%s\n' "$ligne"
    fi
  done < "$fichier" > "$copie"
  mv "$copie" "$fichier"
}

tirer() {
  local fichier="$1" nom="$2"; shift 2
  [ -n "$(lire "$fichier" "$nom")" ] || { ecrire "$fichier" "$nom" "$("$@")"; echo "  $nom : tirée au hasard"; }
}

demander() {
  local fichier="$1" nom="$2" question="$3" visible="${4:-}" valeur etat="vide"
  [ -n "$(lire "$fichier" "$nom")" ] && etat="déjà remplie"
  if [ -n "$visible" ]; then read -r -p "$question [$etat] : " valeur; else read -rs -p "$question [$etat] : " valeur; echo; fi
  # Un copier-coller apporte souvent une espace ou un retour à la ligne.
  valeur="$(printf '%s' "$valeur" | tr -d '\r\n' | sed 's/^[[:space:]]*//; s/[[:space:]]*$//')"
  [ -n "$valeur" ] || return 0
  case "$valeur" in *"'"*) echo "  Refusée : elle contient une apostrophe."; return 0 ;; esac
  ecrire "$fichier" "$nom" "$valeur"
  echo "  enregistrée"
}

echo "1. Clés internes"
tirer .env CVIA_DB_PASSWORD openssl rand -hex 24
tirer .env CVIA_API_DB_PASSWORD openssl rand -hex 24
tirer api.env Jwt__SigningKey openssl rand -base64 32
tirer api.env Identity__Secrets__HashingKey openssl rand -base64 32
if [ -z "$(lire api.env Push__PrivateKey)" ]; then
  # Une clé de notifications : un point de la courbe P-256 (65 octets) et son secret (32 octets), en base64 d'adresse.
  cle="$(openssl ecparam -genkey -name prime256v1 -noout 2> /dev/null)"
  court() { base64 | tr -d '=\n' | tr '/+' '_-'; }
  ecrire api.env Push__PublicKey "$(openssl ec -pubout -outform DER <<< "$cle" 2> /dev/null | tail -c 65 | court)"
  ecrire api.env Push__PrivateKey "$(openssl ec -outform DER <<< "$cle" 2> /dev/null | tail -c +8 | head -c 32 | court)"
  unset cle
  echo "  Push : paire tirée au hasard"
fi

echo "2. Cloudflare"
demander .env CVIA_TUNNEL_TOKEN "Jeton du tunnel"

echo "3. Google"
demander api.env Google__ClientId "Identifiant client" visible
demander api.env Google__ClientSecret "Code secret du client"

echo "4. Notch Pay (les deux, ou aucune)"
demander api.env Billing__Payments__NotchPay__PublicKey "Clé publique"
demander api.env Billing__Payments__NotchPay__WebhookSecret "Clé de hachage"

echo "5. Brevo"
demander api.env Smtp__Username "Identifiant SMTP" visible
demander api.env Smtp__Password "Clé SMTP (une nouvelle)"
demander api.env Smtp__From "Expéditeur, par exemple MakeBestCV <bonjour@makebestcv.com>" visible

echo "6. Gemini et Apify"
demander api.env Ai__Gemini__ApiKey "Clé Gemini"
demander api.env JobSearch__Apify__Token "Jeton Apify (un nouveau)"

echo "7. Contact"
demander api.env JobCatalog__Contact "E-mail que les sites d'emploi peuvent écrire" visible

echo
echo "Terminé. Ce qui est encore vide :"
grep -hE "^[A-Za-z_]+=('')?$" .env api.env | grep -v -e WhatsApp -e CVIA_VERSION | sed "s/=.*//; s/^/  /" || echo "  rien"
echo
echo "Gardez une copie de Identity__Secrets__HashingKey hors du serveur : perdue, plus aucun numéro n'est reconnu."
