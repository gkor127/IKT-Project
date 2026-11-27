# 2. Hálózat, DNS, HTTPS

## IP-cím
Statikus IP (vagy DHCP-foglalás a routeren). Ubuntu: `/etc/netplan/50-cloud-init.yaml`

```yaml
network:
  version: 2
  ethernets:
    enp0s3:            # az interfész neve: ip a
      addresses: [192.168.1.50/24]
      routes:
        - to: default
          via: 192.168.1.1
      nameservers:
        addresses: [192.168.1.1, 1.1.1.1]
```
```bash
sudo netplan apply
```

## DNS-név
A felhasználók egy névvel érjék el, ne IP-vel. Példa: `foglalo.iskola.local`

Lehetőségek (a legjobbtól a legegyszerűbbig):
1. **Iskolai DNS-szerver** (pl. Windows Server DNS / AD): A-rekord `foglalo` → `192.168.1.50`
2. **Router DNS** (ha támogatja a helyi rekordokat)
3. **hosts fájl** a tesztgépeken (csak bemutatóhoz):
   - Windows: `C:\Windows\System32\drivers\etc\hosts`
   - Linux: `/etc/hosts`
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
