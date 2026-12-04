# 6. Biztonsági ellenőrzőlista

## Szerver
- [ ] SSH csak kulccsal, root belépés tiltva
- [ ] `ufw`: csak 22, 80, 443; minden más tiltva
- [ ] SSH-t érdemes csak az iskolai/admin hálózatról engedni: `sudo ufw allow from 192.168.1.0/24 to any port 22`
- [ ] `fail2ban` fut
- [ ] Automatikus biztonsági frissítések bekapcsolva
- [ ] Csak a szükséges szolgáltatások futnak: `sudo ss -tulpn`

## Docker és alkalmazás
- [ ] Az adatbázis portja (5432) **nincs** kiengedve a hostra
- [ ] A compose-ban a proxyn kívül minden port `127.0.0.1`-re kötve (a Docker portjait az ufw nem szűri!)
- [ ] Az Uptime Kuma csak `127.0.0.1`-en figyel
- [ ] A backend konténer nem rootként fut (a Dockerfile `USER app`-pal futtatja)
- [ ] `.env` jogosultsága `600`, nincs a Gitben (`git status` nem mutatja)
- [ ] `JWT_SECRET` és `POSTGRES_PASSWORD` véletlen, erős értékek
- [ ] Az admin alapértelmezett jelszava az első belépés után megváltoztatva
- [ ] `SEED_SAMPLE_DATA` élesen nincs `true`-ra állítva

## HTTPS
- [ ] HTTP automatikusan HTTPS-re irányít
- [ ] Csak TLS 1.2 és 1.3 engedélyezett (`nginx/nginx.conf`)
- [ ] Biztonsági fejlécek (HSTS, X-Frame-Options, X-Content-Type-Options) beállítva – ellenőrzés:
  ```bash
  curl -skI https://localhost | grep -iE "strict|x-frame|x-content"
  ```
- [ ] A CA privát kulcsa (`ca.key`) nincs a szerveren

## Adatok
- [ ] Napi mentés fut, másolat másik gépen is van
- [ ] A visszaállítás ki van próbálva és dokumentálva
- [ ] A mentések is titkosak: személyes adatokat (nevek, e-mail címek) tartalmaznak (GDPR!)

## Felhasználók
- [ ] Kilépő diák/tanár fiókját le kell tiltani (Felhasználók → Szerkesztés → Aktív kikapcsolása)
- [ ] Csak annyi admin legyen, amennyi szükséges

## Ellenőrző eszközök
```bash
nmap -sV <szerver-ip>                           # másik gépről: milyen portok látszanak
docker compose exec backend id                  # nem 0 (root) legyen
sudo lynis audit system                         # átfogó szerver audit (sudo apt install lynis)
```
