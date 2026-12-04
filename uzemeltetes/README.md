# Üzemeltetői dokumentáció

**Operációs rendszer: Debian 13 (trixie).** A szkriptek és a leírások erre készültek.

Ez a mappa a rendszerüzemeltetőknek (hálózatosoknak) szól: mit kaptok a fejlesztőktől,
és mi a ti feladatotok ahhoz, hogy a rendszer egy igazi szerveren, biztonságosan és mentve fusson.

## Mit adnak át a fejlesztők?

- Egy Docker Compose-szal indítható rendszert (`docker-compose.yml` a repó gyökerében)
- Működő, tesztelt alkalmazást: minden push után a CI lefordítja, teszteli, és egy füsttesztet futtat élő rendszeren
- Egy füsttesztet (`scripts/smoke-test.sh`), amivel telepítés után ellenőrizhetitek a működést
- Mentési és visszaállítási szkripteket (`scripts/backup.sh`, `scripts/restore.sh`)
- Egy alap szerverbeállító szkriptet (`scripts/server-setup.sh`)

## Javasolt sorrend

| # | Dokumentum | Mit kell csinálni |
|---|---|---|
| 1 | [01-szerver.md](01-szerver.md) | Debian 13 telepítése, felhasználók, SSH, tűzfal, frissítések, Docker |
| 2 | [02-halozat-dns-https.md](02-halozat-dns-https.md) | IP, DNS-név, tanúsítvány |
| 3 | [03-telepites.md](03-telepites.md) | A rendszer feltelepítése és frissítése |
| 4 | [04-mentes.md](04-mentes.md) | Napi mentés, visszaállítási teszt |
| 5 | [05-monitorozas.md](05-monitorozas.md) | Uptime Kuma, riasztás, naplók |
| 6 | [06-biztonsag.md](06-biztonsag.md) | Biztonsági ellenőrzőlista |
| 7 | [07-hibaelharitas.md](07-hibaelharitas.md) | Ha valami nem működik |
| 8 | [08-email.md](08-email.md) | E-mail értesítések (SMTP) beállítása |
| ✓ | [atadasi-checklist.md](atadasi-checklist.md) | Az átadás feltételei, kipipálandó |

## A rendszer felépítése

```
             Iskolai hálózat
                   │
          ┌────────▼────────┐  80 → átirányít 443-ra
          │  proxy (nginx)  │  443 HTTPS
          └───┬─────────┬───┘
      /api/*  │         │  minden más
     ┌────────▼───┐ ┌───▼────────┐
     │  backend   │ │  frontend  │
     │ ASP.NET 8  │ │  React +   │
     │  :8080     │ │  nginx :80 │
     └────┬───────┘ └────────────┘
          │ belső Docker-hálózat
     ┌────▼───────┐        ┌──────────────┐
     │ PostgreSQL │        │ Uptime Kuma  │ 127.0.0.1:3001
     │  :5432     │        │ (monitorozás)│
     └────────────┘        └──────────────┘
  Volume-ok: db_data (adatbázis), uploads (hibajegy-fotók), kuma_data
```

## Portok

| Szolgáltatás | Port | Kívülről elérhető? |
|---|---|---|
| proxy (nginx) | 80, 443 | **Igen** – csak ezek legyenek nyitva a tűzfalon (+ 22 az SSH-nak) |
| backend | 8080 | Nem, csak a belső Docker-hálózaton |
| frontend | 80 | Nem, csak a belső Docker-hálózaton |
| db (PostgreSQL) | 5432 | **Nem**, és ne is legyen |
| uptime-kuma | 3001 | Csak a szerverről (127.0.0.1), SSH tunnellel |

## Környezeti változók (`.env`)

A `.env` fájl a repó gyökerében van, mintája a `.env.example`. **Soha ne kerüljön Gitbe.**

| Változó | Mire kell | Megjegyzés |
|---|---|---|
| `POSTGRES_DB` | Adatbázis neve | pl. `eszkozfoglalo` |
| `POSTGRES_USER` | Adatbázis-felhasználó | |
| `POSTGRES_PASSWORD` | Adatbázis-jelszó | Erős, véletlen jelszó: `openssl rand -base64 24` |
| `JWT_SECRET` | A bejelentkezési tokenek aláírókulcsa | Min. 32 karakter: `openssl rand -base64 48`. Ha megváltozik, mindenkit kiléptet. |
| `ADMIN_EMAIL` | Az első admin e-mail címe | Csak az első indításkor használja a rendszer |
| `ADMIN_PASSWORD` | Az első admin jelszava | Első belépés után változtassátok meg a felületen (Profil) |
| `SEED_SAMPLE_DATA` | `true` esetén mintatermek és -eszközök | Csak bemutatóhoz/teszthez, élesen ne |
| `APP_URL` | A rendszer címe | Az e-mailekben lévő linkhez |
| `SMTP_*` | E-mail küldés | ld. [08-email.md](08-email.md); ha `SMTP_HOST` üres, nincs küldés |

A backend a `docker-compose.yml`-ben kapja meg ezeket (`DB_CONNECTION` ebből áll össze).

## Fontos végpontok

| Cím | Mire jó |
|---|---|
| `https://<szerver>/` | A webes felület |
| `https://<szerver>/api/health` | Állapot: `{"status":"ok"}` ha a backend és az adatbázis is él (HTTP 200), különben HTTP 503 |
| `https://<szerver>/api/swagger` | API-dokumentáció |

## Ki mit csinál? (határ a fejlesztők és az üzemeltetők között)

| Fejlesztők | Üzemeltetők |
|---|---|
| Alkalmazás kódja, tesztek | Szerver, operációs rendszer, frissítések |
| Dockerfile-ok, `docker-compose.yml` | Hálózat, IP, DNS, tűzfal |
| `/api/health`, naplózás stdoutra | Monitorozás, riasztás, naplók kezelése |
| Konfiguráció környezeti változókból | A `.env` értékei, titkok kezelése |
| Mentési szkript | Mentés ütemezése, másolat máshová, visszaállítási teszt |
| CI (build, teszt) | Telepítés a szerverre (kézi vagy CD) |

Ha a `docker-compose.yml`-ben, a portokban vagy a környezeti változókban bármit változtatni kell, **egyeztessetek a fejlesztőkkel**.
