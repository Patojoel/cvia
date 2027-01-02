#!/usr/bin/env bash
# Crée le compte du pipeline GitHub. Sa clé SSH ne peut lancer que deploy/livraison.sh, avec un seul argument. Peut être relancé.
# En root, sur le serveur : compte-livraison.sh "ssh-ed25519 AAAA... makecvjob-pipeline"
set -euo pipefail
cle="${1:-}"
script=/opt/makecvjob/deploy/livraison.sh
[[ "$cle" =~ ^ssh-ed25519\ [A-Za-z0-9+/=]+(\ [A-Za-z0-9._@-]+)?$ ]] || { echo "Il faut la clé publique ed25519 du pipeline."; exit 2; }

# Ni mot de passe, ni groupe docker : ce groupe vaut root.
id livraison > /dev/null 2>&1 || useradd --create-home --shell /bin/bash livraison
usermod --lock --groups "" livraison

# Tout appartient à root : le compte ne peut changer ni sa clé, ni le script.
install -d -m 755 -o root -g root /home/livraison/.ssh
printf 'command="sudo %s \\"$SSH_ORIGINAL_COMMAND\\"",restrict %s\n' "$script" "$cle" > /home/livraison/.ssh/authorized_keys
chown root:root /home/livraison/.ssh/authorized_keys && chmod 644 /home/livraison/.ssh/authorized_keys
chown -R root:root /opt/makecvjob && chmod -R go-w /opt/makecvjob

regle="$(mktemp)"
echo "livraison ALL=(root) NOPASSWD: $script" > "$regle"
visudo -cqf "$regle" && install -m 440 -o root -g root "$regle" /etc/sudoers.d/livraison
rm -f "$regle"
echo "Compte « livraison » prêt."
