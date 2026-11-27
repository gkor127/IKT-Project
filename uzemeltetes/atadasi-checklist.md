# Átadási checklist (üzemeltetés)

Akkor kész az üzemeltetői rész, ha minden pont ki van pipálva, és van róla bizonyíték (képernyőkép vagy parancskimenet a dokumentációban).

## Szerver
- [ ] A szerver/VM fut, statikus IP-vel
- [ ] SSH csak kulccsal, root tiltva
- [ ] Tűzfal: csak 22, 80, 443
- [ ] fail2ban és automatikus frissítések bekapcsolva

## Hálózat
- [ ] DNS-név működik a kliensgépekről
- [ ] HTTPS működik, HTTP átirányít
- [ ] Az adatbázis kívülről nem érhető el (nmap-pel ellenőrizve)

## Telepítés
- [ ] `docker compose up -d --build` után minden konténer fut
- [ ] `scripts/smoke-test.sh` minden pontja OK
- [ ] Az admin alapértelmezett jelszava megváltoztatva
- [ ] A szerver újraindítása után a rendszer magától elindul

## Mentés
- [ ] Napi mentés cronból fut
- [ ] Másolat másik gépen is van
- [ ] Visszaállítási teszt elvégezve és jegyzőkönyvezve

## E-mail
- [ ] SMTP beállítva (`08-email.md`), egy tesztfoglalás visszaigazoló levele megérkezett

## Monitorozás
- [ ] Uptime Kuma: API, weboldal, adatbázis figyelő zöld
- [ ] Riasztás megérkezik, ha a backend leáll (kipróbálva)
- [ ] Napló rotáció beállítva

## Dokumentáció
- [ ] Szerver adatai (IP, DNS-név, OS, erőforrások) leírva
- [ ] Hol van a `.env` és a tanúsítványok másolata (titkos helyen!)
- [ ] Ki fér hozzá a szerverhez (SSH-kulcsok listája)

## Bemutatóra (üzemeltetői rész)
1. `docker compose ps` – minden fut
2. Uptime Kuma: minden zöld
3. `docker compose stop backend` → riasztás érkezik → `docker compose start backend`
4. Mentés → adat „elrontása” → `restore.sh` → az adatok visszajöttek
5. `nmap` kívülről: csak 22, 80, 443
