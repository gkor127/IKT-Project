# 1. Szerver előkészítése

## Hardver / VM minimum

| | Minimum | Ajánlott |
|---|---|---|
| CPU | 2 mag | 2–4 mag |
| RAM | 2 GB | 4 GB |
| Lemez | 20 GB | 40 GB (mentéseknek is) |
| OS | Ubuntu Server 24.04 LTS vagy Debian 12 | |

Teszteléshez elég egy VirtualBox/Proxmox/Hyper-V VM **bridged** hálózattal, hogy a többi gépről is elérhető legyen.

## Lépések

### 1. Telepítés
- Ubuntu Server minimal telepítés, OpenSSH szerverrel
- Statikus IP-cím (ld. [02-halozat-dns-https.md](02-halozat-dns-https.md))
- Gépnév: pl. `foglalo`

### 2. Felhasználó és SSH-kulcs
A saját gépeden:
```bash
ssh-keygen -t ed25519
ssh-copy-id <felhasznalo>@<szerver-ip>
```
Ellenőrizd, hogy jelszó nélkül be tudsz lépni. **Csak utána** tiltsd le a jelszavas belépést:

`/etc/ssh/sshd_config`:
```
PasswordAuthentication no
PermitRootLogin no
```
```bash
sudo systemctl restart ssh
```
> Egy másik terminálban maradj belépve, amíg ki nem próbáltad, hogy működik, különben kizárhatod magad.

### 3. Alapbeállítás szkripttel
A repó `scripts/server-setup.sh` szkriptje elvégzi:
- `ufw` tűzfal: csak 22, 80, 443 nyitva
- `fail2ban` (SSH brute force ellen)
- automatikus biztonsági frissítések (`unattended-upgrades`)
- Docker telepítése

```bash
sudo ./scripts/server-setup.sh
```
Futtatás előtt nézzétek át, és értsétek, mit csinál.

### 4. Docker jogosultság
```bash
sudo usermod -aG docker <felhasznalo>
# ki- és bejelentkezés után:
docker run --rm hello-world
```

### 5. Időzóna, idő
```bash
sudo timedatectl set-timezone Europe/Budapest
timedatectl   # "System clock synchronized: yes" legyen
```
A pontos idő fontos: a bejelentkezési tokenek lejárata és a foglalások ettől függenek.

## Ellenőrzés
- [ ] SSH csak kulccsal működik, root nem tud belépni
- [ ] `sudo ufw status` → csak 22, 80, 443
- [ ] `sudo fail2ban-client status sshd` fut
- [ ] `docker compose version` működik
- [ ] Az idő szinkronizált
