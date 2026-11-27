#!/usr/bin/env bash
# Alap szerverbeállítás Ubuntu/Debian rendszeren (rootként vagy sudo-val futtasd).
# Átnézés nélkül NE futtasd éles gépen!
set -euo pipefail

apt-get update
apt-get install -y ufw fail2ban unattended-upgrades ca-certificates curl

# Tűzfal: csak SSH, HTTP, HTTPS
ufw default deny incoming
ufw default allow outgoing
ufw allow 22/tcp
ufw allow 80/tcp
ufw allow 443/tcp
ufw --force enable

# Brute force védelem és automatikus biztonsági frissítések
systemctl enable --now fail2ban
dpkg-reconfigure -f noninteractive unattended-upgrades

# Docker telepítése (hivatalos script)
if ! command -v docker >/dev/null; then
  curl -fsSL https://get.docker.com | sh
fi

echo "Kész. Következő lépés: SSH kulcsos belépés beállítása, majd jelszavas SSH tiltása"
echo "(/etc/ssh/sshd_config: PasswordAuthentication no, PermitRootLogin no)"
