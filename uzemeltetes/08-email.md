# 8. E-mail értesítések (SMTP)

A rendszer ezekben az esetekben küld e-mailt:

| Esemény | Címzett |
|---|---|
| Új foglalás | A foglaló (visszaigazolás) |
| Az admin lemondja valaki más foglalását | A foglaló |
| Új hibajegy | Minden aktív admin |
| Hibajegy státuszváltás | A bejelentő |
| Megjegyzés egy jegyhez | A másik fél (admin írt → bejelentő; bejelentő írt → felelős admin) |

A levelek háttérben, sorból mennek ki (3 próbálkozás). Ha az SMTP-szerver nem elérhető, a foglalás/jegy ettől még létrejön, a hiba a backend naplójába kerül.

## Beállítás (`.env`)

| Változó | Példa | Megjegyzés |
|---|---|---|
| `APP_URL` | `https://foglalo.iskola.local` | Ez a link kerül a levelek aljára |
| `SMTP_HOST` | `smtp.iskola.hu` | **Ha üres, nincs küldés**, a levelek csak a naplóba kerülnek |
| `SMTP_PORT` | `587` | 587 = STARTTLS, 25 = belső relay |
| `SMTP_USER` | `eszkozfoglalo@iskola.hu` | Üresen hagyva nincs bejelentkezés (belső relay) |
| `SMTP_PASSWORD` | | Alkalmazásjelszó, ne a fő jelszó |
| `SMTP_FROM` | `eszkozfoglalo@iskola.hu` | Feladó cím; sok szerver csak a bejelentkezett fiók címét engedi |
| `SMTP_STARTTLS` | `true` | `false` csak belső, megbízható relay esetén |

Módosítás után: `docker compose up -d` (a backend újraindul).

### Lehetséges SMTP-szerverek
- **Iskolai levelezés** (Microsoft 365 / Google Workspace): egy külön fiók az alkalmazásnak, alkalmazásjelszóval
  - Microsoft 365: `smtp.office365.com`, port 587
  - Google: `smtp.gmail.com`, port 587 (2 lépcsős azonosítás + alkalmazásjelszó kell)
- **Saját belső relay** (pl. Postfix), ha az iskola hálózatán van ilyen

## Tesztelés Mailpittel (valódi küldés nélkül)

A `docker-compose.mailtest.yml` elindít egy teszt-levelezőszervert. A levelek nem mennek ki, hanem egy webes felületen nézhetők meg:

```bash
docker compose -f docker-compose.yml -f docker-compose.mailtest.yml up -d
# a szerveren: http://localhost:8025  (vagy SSH tunnel: ssh -L 8025:127.0.0.1:8025 ...)
```
Ezt csak tesztre/bemutatóra használjátok; élesen a sima `docker compose up -d` kell.

## Ellenőrzés
```bash
docker compose logs backend | grep -i "e-mail"
```
- `[E-MAIL, nincs SMTP]` → nincs beállítva `SMTP_HOST`, csak naplóz
- `E-mail küldése sikertelen` → rossz host/port/jelszó, vagy a tűzfal blokkolja a kimenő 587-es portot

## Hibaelhárítás
| Hiba a naplóban | Ok |
|---|---|
| `Authentication failed` | Rossz felhasználó/jelszó, vagy alkalmazásjelszó kell |
| `Connection refused` / timeout | Rossz host/port, vagy a tűzfal blokkolja a kimenő forgalmat (`ufw` alapból engedi a kimenőt) |
| `Sender address rejected` | Az `SMTP_FROM` nem egyezik a bejelentkezett fiókkal |
| A levél spambe kerül | A feladó domainhez SPF/DKIM beállítás kell (a levelezés adminja tudja) |
