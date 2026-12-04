# 1. Szerver előkészítése (Debian 13)

## Hardver / VM minimum

| | Minimum | Ajánlott |
|---|---|---|
| CPU | 2 mag | 2–4 mag |
| RAM | 2 GB | 4 GB |
| Lemez | 20 GB | 40 GB (mentéseknek is) |
| OS | **Debian 13 (trixie)**, 64 bites (amd64) | |

Teszteléshez elég egy VirtualBox/Proxmox/Hyper-V VM **bridged** hálózattal, hogy a többi gépről is elérhető legyen.

## Lépések

### 1. Debian telepítése
- Telepítő: `debian-13.x.x-amd64-netinst.iso` a debian.org-ról
- Gépnév: pl. `foglalo`, tartomány: pl. `iskola.local`
- **Root jelszó:** adj meg egyet (vagy hagyd üresen: ekkor a sima felhasználó automatikusan sudo-jogot kap, és nincs root-jelszó)
- Hozz létre egy sima felhasználót (pl. `admin`)
- Szoftverválasztásnál (tasksel) **csak** ezt jelöld be:
  - [x] SSH server
  - [x] standard system utilities
  - [ ] Debian desktop environment – **ne!** (szerveren nem kell grafikus felület)

### 2. Alapbeállítás szkripttel
A gépen (konzolon vagy SSH-n) rootként:
```bash
su -
apt-get update && apt-get install -y git
git clone https://github.com/gkor127/IKT-Project.git /opt/eszkozfoglalo
cd /opt/eszkozfoglalo
./scripts/server-setup.sh admin        # a te felhasználód neve
```
A `scripts/server-setup.sh` elvégzi:
- `sudo` telepítése, a felhasználó sudo- és docker-jogot kap
- `ufw` tűzfal: csak 22, 80, 443 nyitva
- `fail2ban` az SSH ellen, **systemd backenddel** (Debian 13-on nincs `/var/log/auth.log`, a naplók a journaldben vannak)
- automatikus biztonsági frissítések (`unattended-upgrades`)
- időzóna: Europe/Budapest
- Docker és Docker Compose a **hivatalos Docker tárolóból** (nem a Debian régebbi `docker.io` csomagja)
- Docker naplók méretkorlátja

Utána jelentkezz ki és be (hogy a sudo- és docker-csoport érvényes legyen), majd:
```bash
sudo whoami                 # root
docker run --rm hello-world
sudo chown -R $USER /opt/eszkozfoglalo
```

### 3. SSH-kulcsos belépés
A **saját gépeden** (Windowson PowerShellben is működik):
```bash
ssh-keygen -t ed25519
ssh-copy-id admin@<szerver-ip>
```
Windowson nincs `ssh-copy-id`, helyette:
```powershell
type $env:USERPROFILE\.ssh\id_ed25519.pub | ssh admin@<szerver-ip> "mkdir -p ~/.ssh && cat >> ~/.ssh/authorized_keys"
```
Ellenőrizd, hogy jelszó nélkül be tudsz lépni. **Csak utána** tiltsd le a jelszavas belépést egy külön fájlban:
```bash
sudo tee /etc/ssh/sshd_config.d/10-biztonsag.conf <<'EOF'
PasswordAuthentication no
PermitRootLogin no
EOF
sudo sshd -t && sudo systemctl restart ssh
```
> Egy másik terminálban maradj belépve, amíg ki nem próbáltad, hogy működik, különben kizárhatod magad.

### 4. Idő
```bash
timedatectl   # "System clock synchronized: yes" legyen
```
Ha `no`: `sudo apt install systemd-timesyncd`. A pontos idő fontos: a bejelentkezési tokenek lejárata és a foglalások ettől függenek.

## Fontos: Docker és ufw
A Docker a konténerek portjait az `ufw` szabályai **mellett** nyitja ki, az `ufw` ezeket nem szűri.
Ezért a `docker-compose.yml`-ben csak a proxy (80, 443) van kiengedve mindenkinek, a többi szolgáltatás
(Uptime Kuma, Mailpit) csak `127.0.0.1`-re, az adatbázis pedig sehova. **Új portot csak így adjatok hozzá.**

## Ellenőrzés
- [ ] SSH csak kulccsal működik, root nem tud belépni
- [ ] `sudo ufw status` → csak 22, 80, 443
- [ ] `sudo fail2ban-client status sshd` → fut
- [ ] `docker compose version` működik a sima felhasználóval
- [ ] `systemctl status unattended-upgrades` → active
- [ ] Az idő szinkronizált
