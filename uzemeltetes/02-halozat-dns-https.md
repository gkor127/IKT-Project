# 2. Hálózat, DNS, HTTPS

## IP-cím
Statikus IP (vagy DHCP-foglalás a routeren, az a legegyszerűbb).

Debian 13 alapból az `ifupdown`-t használja: `/etc/network/interfaces`

```bash
ip a                     # az interfész neve, pl. enp0s3 vagy ens18
sudo nano /etc/network/interfaces
```
A meglévő `iface ... inet dhcp` sort cseréld le erre (a nevet és a címeket igazítsd a hálózathoz):
```
auto enp0s3
iface enp0s3 inet static
    address 192.168.1.50/24
    gateway 192.168.1.1
```
DNS-szerverek: `/etc/resolv.conf`
```
nameserver 192.168.1.1
nameserver 1.1.1.1
```
```bash
sudo systemctl restart networking
ip a show enp0s3         # megjelent az új cím?
ping -c2 1.1.1.1
```
> SSH-n keresztül ez megszakíthatja a kapcsolatot; a hibás beállítás javításához konzol kell (VM-nél a hypervisor konzolja).

## DNS-név
A felhasználók egy névvel érjék el, ne IP-vel. Példa: `foglalo.iskola.local`

Lehetőségek (a legjobbtól a legegyszerűbbig):
1. **Iskolai DNS-szerver** (pl. Windows Server DNS / AD): A-rekord `foglalo` → `192.168.1.50`
2. **Router DNS** (ha támogatja a helyi rekordokat)
3. **hosts fájl** a tesztgépeken (csak bemutatóhoz):
   - Windows: `C:\Windows\System32\drivers\etc\hosts`
   - Linux: `/etc/hosts`
   - A szerveren magán is érdemes felvenni a `/etc/hosts`-ba
   ```
   192.168.1.50   foglalo.iskola.local
   ```

## HTTPS-tanúsítvány

Az nginx a `nginx/certs/server.crt` és `nginx/certs/server.key` fájlokat használja. Ezek **nem kerülnek Gitbe**.

### A) Belső hálózat: saját CA (ajánlott iskolán belül)
Így a böngészők nem jeleznek hibát, ha a CA-t telepítitek a gépekre.

```bash
# 1. Saját CA (egyszer)
openssl req -x509 -new -nodes -newkey rsa:4096 -days 1825 \
  -keyout ca.key -out ca.crt -subj "/CN=Iskola Belso CA"

# 2. Szervertanúsítvány a CA-val aláírva
openssl req -new -nodes -newkey rsa:2048 \
  -keyout server.key -out server.csr -subj "/CN=foglalo.iskola.local"
printf "subjectAltName=DNS:foglalo.iskola.local,IP:192.168.1.50" > san.ext
openssl x509 -req -in server.csr -CA ca.crt -CAkey ca.key -CAcreateserial \
  -out server.crt -days 825 -extfile san.ext

cp server.crt server.key nginx/certs/
```
- A `ca.crt`-t telepítsétek a kliensgépekre (Windows: „Megbízható legfelső szintű hitelesítésszolgáltatók”, GPO-val is mehet)
- A `ca.key`-t tartsátok biztonságos helyen, **ne a szerveren**

### B) Gyors teszt: self-signed
```bash
cd nginx/certs
openssl req -x509 -nodes -days 365 -newkey rsa:2048 \
  -keyout server.key -out server.crt -subj "/CN=foglalo.iskola.local"
```
A böngésző figyelmeztetni fog, de működik.

### C) Nyilvános domain: Let's Encrypt
Csak ha a szerver interneten elérhető, és van valódi domain:
```bash
sudo apt install certbot
docker compose stop proxy
sudo certbot certonly --standalone -d foglalo.pelda.hu
sudo cp /etc/letsencrypt/live/foglalo.pelda.hu/fullchain.pem nginx/certs/server.crt
sudo cp /etc/letsencrypt/live/foglalo.pelda.hu/privkey.pem nginx/certs/server.key
docker compose start proxy
```
A megújítást (90 naponta) automatizálni kell (certbot timer + deploy hook, ami átmásolja és újraindítja a proxyt).

## Ellenőrzés
- [ ] `ping foglalo.iskola.local` egy kliensgépről a jó IP-t adja
- [ ] `http://foglalo.iskola.local` → átirányít `https://`-re
- [ ] A böngésző (saját CA esetén) nem jelez tanúsítványhibát
- [ ] `nmap <szerver-ip>` kívülről csak 22, 80, 443 portot mutat
