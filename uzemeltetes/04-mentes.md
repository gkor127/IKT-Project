# 4. Mentés és visszaállítás

> Mentés csak akkor ér valamit, ha vissza is lehet állítani. **A visszaállítást ki kell próbálni és dokumentálni.**

## Mit kell menteni?

| Mit | Hol | Hogyan |
|---|---|---|
| Adatbázis | `db_data` Docker volume | `scripts/backup.sh` (pg_dump) |
| Hibajegy-fotók | `uploads` Docker volume | `scripts/backup.sh` (tar.gz) |
| `.env` | `/opt/eszkozfoglalo/.env` | Kézzel, biztonságos helyre (titkokat tartalmaz) |
| Tanúsítványok | `nginx/certs/` | Kézzel, biztonságos helyre |
| Uptime Kuma beállításai | `kuma_data` volume | Opcionális (a felületen is exportálható) |

A kód a GitHubon van, azt nem kell menteni.

## Napi automatikus mentés

```bash
sudo mkdir -p /var/backups/eszkozfoglalo && sudo chown $USER /var/backups/eszkozfoglalo
crontab -e
```
```
0 2 * * * /opt/eszkozfoglalo/scripts/backup.sh >> /var/log/eszkozfoglalo-backup.log 2>&1
```
- Minden éjjel 2-kor fut
- 14 napnál régebbi mentéseket törli (`KEEP_DAYS` környezeti változóval állítható)
- A naplót a `/var/log/eszkozfoglalo-backup.log` fájlba írja (a fájlnak írhatónak kell lennie a felhasználó számára)

## Másolat másik gépre (3-2-1 szabály)
Ha a szerver lemeze tönkremegy, a rajta lévő mentés is elvész. Kell egy másolat máshol is.
A `backup.sh` végén lévő `rsync` sort kell beállítani, pl.:
```bash
rsync -a /var/backups/eszkozfoglalo/ backup@192.168.1.60:/backups/eszkozfoglalo/
```
(SSH-kulcs a backup géphez, jelszó nélkül.) Alternatíva: NAS, iskolai fájlszerver.

## Visszaállítás

```bash
cd /opt/eszkozfoglalo
ls -lh /var/backups/eszkozfoglalo/
./scripts/restore.sh /var/backups/eszkozfoglalo/db_2026-11-27_0200.sql.gz \
                     /var/backups/eszkozfoglalo/uploads_2026-11-27_0200.tar.gz
```
A szkript megerősítést kér, leállítja a backendet, újra létrehozza az adatbázist, betölti a mentést, elindítja a backendet, majd (ha megadtátok a második fájlt) visszaállítja a fotókat.

> Az adatbázis és a fotók mentését **ugyanabból az időpontból** állítsátok vissza, különben a jegyeknél hiányozhat a kép.

## Visszaállítási teszt (kötelező, dokumentálni kell!)

1. Jegyezzétek fel, mi van most a rendszerben (pl. hány eszköz, egy konkrét foglalás)
2. `./scripts/backup.sh`
3. „Rontsátok el”: töröljetek a felületen egy eszközt, hozzatok létre egy újat
4. `./scripts/restore.sh <a 2. lépés mentése>`
5. Ellenőrizzétek: a törölt eszköz visszajött, az új eltűnt
6. `./scripts/smoke-test.sh ...` → minden OK

Jegyzőkönyv sablon:

| Dátum | Mentés fájlja | Mérete | Visszaállítás ideje | Eredmény | Ki végezte |
|---|---|---|---|---|---|
| | | | | | |
