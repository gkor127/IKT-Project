#!/usr/bin/env bash
# Alap szerverbeállítás Debian 13 (trixie) rendszeren. Rootként futtasd:
#   su -            (vagy: sudo -i, ha már van sudo)
#   ./scripts/server-setup.sh <felhasznalonev>
# A <felhasznalonev> az a sima felhasználó, akit a telepítéskor létrehoztál:
# sudo- és docker-jogot kap.
# Átnézés nélkül NE futtasd éles gépen!
set -euo pipefail

FELHASZNALO="${1:-}"

if [ "$(id -u)" -ne 0 ]; then
  echo "Rootként kell futtatni (su - vagy sudo -i)."
  exit 1
fi

. /etc/os-release
if [ "$ID" != "debian" ]; then
  echo "Figyelem: ez a szkript Debianra készült, ez a rendszer: $PRETTY_NAME"
  read -r -p "Folytatod? (igen/nem) " v
  [ "$v" = "igen" ] || exit 1
fi
echo "Rendszer: $PRETTY_NAME"

# --- Alapcsomagok ---
apt-get update
apt-get install -y sudo ufw fail2ban python3-systemd unattended-upgrades apt-listchanges \
  ca-certificates curl git openssl

# --- Felhasználó: sudo jog ---
if [ -n "$FELHASZNALO" ]; then
  usermod -aG sudo "$FELHASZNALO"
  echo "$FELHASZNALO sudo jogot kapott (újra be kell jelentkeznie)."
fi

# --- Tűzfal: csak SSH, HTTP, HTTPS ---
ufw default deny incoming
ufw default allow outgoing
ufw allow 22/tcp
ufw allow 80/tcp
ufw allow 443/tcp
ufw --force enable

# --- fail2ban ---
# Debian 13-on nincs /var/log/auth.log, az SSH a systemd naplójába (journald) ír,
# ezért a fail2ban-nak a systemd backendet kell használnia.
cat > /etc/fail2ban/jail.local <<'EOF'
[DEFAULT]
backend  = systemd
bantime  = 1h
findtime = 10m
maxretry = 5

[sshd]
enabled = true
EOF
systemctl enable --now fail2ban
systemctl restart fail2ban

# --- Automatikus biztonsági frissítések ---
cat > /etc/apt/apt.conf.d/20auto-upgrades <<'EOF'
APT::Periodic::Update-Package-Lists "1";
APT::Periodic::Unattended-Upgrade "1";
EOF
systemctl enable --now unattended-upgrades

# --- Időzóna ---
timedatectl set-timezone Europe/Budapest

# --- Docker (hivatalos Docker apt-tárolóból, nem a Debian docker.io csomagja) ---
if ! command -v docker >/dev/null; then
  install -m 0755 -d /etc/apt/keyrings
  curl -fsSL https://download.docker.com/linux/debian/gpg -o /etc/apt/keyrings/docker.asc
  chmod a+r /etc/apt/keyrings/docker.asc
  cat > /etc/apt/sources.list.d/docker.sources <<EOF
Types: deb
URIs: https://download.docker.com/linux/debian
Suites: $VERSION_CODENAME
Components: stable
Architectures: $(dpkg --print-architecture)
Signed-By: /etc/apt/keyrings/docker.asc
EOF
  apt-get update
  apt-get install -y docker-ce docker-ce-cli containerd.io docker-buildx-plugin docker-compose-plugin
fi
systemctl enable --now docker

# Docker naplók korlátozása (ld. uzemeltetes/05-monitorozas.md)
if [ ! -f /etc/docker/daemon.json ]; then
  cat > /etc/docker/daemon.json <<'EOF'
{
  "log-driver": "json-file",
  "log-opts": { "max-size": "10m", "max-file": "5" }
}
EOF
  systemctl restart docker
fi

if [ -n "$FELHASZNALO" ]; then
  usermod -aG docker "$FELHASZNALO"
fi

echo
echo "Kész. Ellenőrzés:"
echo "  ufw status:      $(ufw status | head -1)"
echo "  fail2ban sshd:   $(fail2ban-client status sshd >/dev/null 2>&1 && echo fut || echo HIBA)"
echo "  docker:          $(docker --version)"
echo "  docker compose:  $(docker compose version --short)"
echo
echo "Következő lépés: SSH-kulcsos belépés beállítása, majd jelszavas SSH tiltása"
echo "(uzemeltetes/01-szerver.md, 2. lépés). FIGYELEM: a Docker által kiengedett portokat"
echo "az ufw NEM szűri – ezért vannak a belső portok csak 127.0.0.1-re kötve a compose-ban."
