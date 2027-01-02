#!/usr/bin/env bash
# Prépare un Ubuntu 24.04 neuf : connexion par clé seulement, pare-feu, mises à jour, Docker. Peut être relancé.
# À lancer en root, une clé SSH déjà acceptée : ssh makecvjob 'bash -s' < deploy/preparer-serveur.sh
set -euo pipefail
export DEBIAN_FRONTEND=noninteractive

[ -s /root/.ssh/authorized_keys ] || { echo "Aucune clé SSH : fermer les mots de passe enfermerait dehors."; exit 1; }

echo "1. Connexion par clé seulement"
# Le premier réglage lu gagne : ce fichier passe avant ceux de l'hébergeur.
cat > /etc/ssh/sshd_config.d/00-makecvjob.conf <<'REGLAGES'
PasswordAuthentication no
KbdInteractiveAuthentication no
PermitRootLogin prohibit-password
MaxAuthTries 4
X11Forwarding no
REGLAGES
sshd -t
systemctl reload ssh

echo "2. Pare-feu : rien n'entre, sauf SSH"
ufw default deny incoming > /dev/null
ufw default allow outgoing > /dev/null
ufw limit 22/tcp > /dev/null
ufw --force enable > /dev/null

echo "3. Heure du Cameroun (la lecture des sites va de 0 h à 5 h) et mémoire de secours"
timedatectl set-timezone Africa/Douala
if [ ! -f /swapfile ]; then
  fallocate -l 4G /swapfile && chmod 600 /swapfile && mkswap /swapfile > /dev/null && swapon /swapfile
  echo '/swapfile none swap sw 0 0' >> /etc/fstab
fi
echo 'vm.swappiness=10' > /etc/sysctl.d/60-makecvjob.conf && sysctl -q --system

echo "4. Mises à jour, puis automatiques chaque jour"
apt-get -qq update
apt-get -qq -y -o Dpkg::Options::=--force-confold upgrade > /dev/null
apt-get -qq -y install ca-certificates curl git unattended-upgrades > /dev/null
printf 'APT::Periodic::Update-Package-Lists "1";\nAPT::Periodic::Unattended-Upgrade "1";\n' > /etc/apt/apt.conf.d/20auto-upgrades
# Un correctif du noyau ne sert qu'après un redémarrage : à 6 h, après la lecture des sites et la sauvegarde.
printf 'Unattended-Upgrade::Automatic-Reboot "true";\nUnattended-Upgrade::Automatic-Reboot-Time "06:00";\n' > /etc/apt/apt.conf.d/52makecvjob

echo "5. Docker, depuis le dépôt officiel"
if ! command -v docker > /dev/null; then
  install -m 0755 -d /etc/apt/keyrings
  curl -fsSL https://download.docker.com/linux/ubuntu/gpg -o /etc/apt/keyrings/docker.asc
  chmod a+r /etc/apt/keyrings/docker.asc
  . /etc/os-release
  echo "deb [arch=$(dpkg --print-architecture) signed-by=/etc/apt/keyrings/docker.asc] https://download.docker.com/linux/ubuntu $VERSION_CODENAME stable" \
    > /etc/apt/sources.list.d/docker.list
  apt-get -qq update
  apt-get -qq -y install docker-ce docker-ce-cli containerd.io docker-buildx-plugin docker-compose-plugin > /dev/null
fi
systemctl enable --now docker > /dev/null 2>&1

echo "Terminé : $(docker --version), $(docker compose version)"
[ -f /var/run/reboot-required ] && echo "Un redémarrage est demandé par les mises à jour."
exit 0
