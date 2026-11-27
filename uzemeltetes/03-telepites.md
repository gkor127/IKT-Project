# 3. Telepítés és frissítés

## Első telepítés

```bash
# 1. Kód letöltése
sudo mkdir -p /opt/eszkozfoglalo && sudo chown $USER /opt/eszkozfoglalo
git clone https://github.com/gkor127/IKT-Project.git /opt/eszkozfoglalo
cd /opt/eszkozfoglalo

# 2. Titkok
cp .env.example .env
nano .env                 # MINDEN értéket írjatok át, ld. README táblázat
chmod 600 .env

# 3. Tanúsítvány
# ld. 02-halozat-dns-https.md -> nginx/certs/server.crt és server.key

# 4. Indítás
docker compose up -d --build

# 5. Ellenőrzés
docker compose ps                         # mind "running" / "healthy"
curl -k https://localhost/api/health      # {"status":"ok",...}
./scripts/smoke-test.sh https://localhost "$ADMIN_EMAIL" "$ADMIN_PASSWORD"
```

A füstteszt létrehoz egy teszteszközt, foglalást, hibajegyet és felhasználót, majd **eszközt és felhasználót törli**.
A foglalás és a jegy az eszközzel együtt törlődik.

## Első belépés után
1. Lépjetek be az admin fiókkal
2. **Profil → Jelszó módosítása** (a `.env`-ben lévő jelszót ne használjátok tovább)
3. Hozzátok létre a termeket, eszközöket, felhasználókat

## Frissítés új verzióra

```bash
cd /opt/eszkozfoglalo
./scripts/backup.sh                # frissítés előtt MINDIG mentés
git pull
docker compose up -d --build
docker compose ps
./scripts/smoke-test.sh https://localhost <admin-email> '<admin-jelszo>'
```

Az adatbázis-séma frissítése automatikus: a backend induláskor lefuttatja az új EF migrációkat.

### Visszaállás az előző verzióra (rollback)
```bash
git log --oneline -5                # az előző jó commit
git checkout <commit>
docker compose up -d --build
```
Ha a hibás verzió már módosította az adatbázist: visszaállítás a frissítés előtti mentésből (ld. [04-mentes.md](04-mentes.md)).

## Hasznos parancsok

| Parancs | Mit csinál |
|---|---|
| `docker compose ps` | Konténerek állapota |
| `docker compose logs -f backend` | Backend naplója élőben |
| `docker compose restart backend` | Backend újraindítása |
| `docker compose down` | Leállítás (az adatok megmaradnak a volume-ban) |
| `docker compose down -v` | **Leállítás ÉS az adatbázis törlése** – éles rendszeren soha |
| `docker system prune` | Régi image-ek takarítása (lemezhely) |

## Automatikus indulás
A konténerek `restart: unless-stopped` beállításúak: a szerver újraindítása után maguktól elindulnak, ha a Docker szolgáltatás engedélyezve van (`sudo systemctl enable docker`).

## Opcionális: automatikus telepítés (CD)
A CI már ellenőrzi a kódot. A következő lépés lehet, hogy sikeres CI után a szerver magától frissüljön, pl.:
- GitHub Actions **self-hosted runner** a szerveren, ami a `main` ágra futtatja a frissítési lépéseket, vagy
- egy cron, ami 5 percenként megnézi, van-e új commit (`git fetch` + összehasonlítás), és ha igen, frissít

Ezt egyeztessétek a fejlesztőkkel.
