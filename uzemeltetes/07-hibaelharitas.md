# 7. Hibaelhárítás

Első lépés mindig:
```bash
cd /opt/eszkozfoglalo
docker compose ps
docker compose logs --tail 50 <szolgáltatás>
```

| Tünet | Valószínű ok | Megoldás |
|---|---|---|
| Az oldal nem tölt be | A proxy nem fut vagy a tűzfal blokkol | `docker compose ps proxy`, `sudo ufw status` |
| `502 Bad Gateway` | A backend vagy a frontend nem fut / még indul | `docker compose logs backend`; induláskor várj 10-20 mp-et |
| A proxy nem indul | Hiányzik a tanúsítvány | `ls nginx/certs/` → `server.crt` és `server.key` kell |
| Backend: `Hiányzik a DB_CONNECTION` | `.env` hiányzik vagy hibás | `.env` ellenőrzése, `docker compose up -d` |
| Backend: `A JWT_SECRET legalább 32 karakter...` | Túl rövid titok | Hosszabb `JWT_SECRET` a `.env`-be |
| `/api/health` → 503 `db_error` | Az adatbázis nem érhető el | `docker compose logs db`, `docker compose restart db` |
| Bejelentkezés: „Hibás e-mail vagy jelszó” az adminnal | Az admin csak az **első** induláskor jön létre; később a `.env` módosítása nem hat | Másik adminnal jelszócsere, vagy ld. lent |
| Mindenki kiléptetődik | Megváltozott a `JWT_SECRET` | Ez normális, újra be kell lépni |
| Tanúsítványhiba a böngészőben | Self-signed tanúsítvány / a CA nincs telepítve a gépen | ld. [02-halozat-dns-https.md](02-halozat-dns-https.md) |
| Lemez megtelt | Mentések, Docker image-ek, naplók | `df -h`, `docker system prune`, napló rotáció, `KEEP_DAYS` |
| Fotó feltöltés: `413 Request Entity Too Large` | Az nginx korlátja kisebb, mint a fotó | `nginx/nginx.conf`: `client_max_body_size` (most 10m, a backend max. 5 MB-ot enged) |
| Fotó feltöltés: 500-as hiba | Az `uploads` mappa nem írható | `docker compose exec backend ls -ld /app/uploads` → `app` legyen a tulajdonos |
| `sudo: command not found` / nincs sudo jog | Debianon a telepítő nem mindig ad sudót | `su -`, majd `usermod -aG sudo <név>`, ki-/bejelentkezés |
| `permission denied ... docker.sock` | A felhasználó nincs a docker csoportban | `sudo usermod -aG docker $USER`, ki-/bejelentkezés |
| Lassú | Kevés RAM | `docker stats`, `free -h` |

## Elfelejtett admin jelszó

Ha van másik admin: Felhasználók → Szerkesztés → új jelszó.

Ha nincs, az adatbázisban kell átírni. Először egy jelszó-hash kell (bcrypt):
```bash
docker run --rm python:3-alpine sh -c \
  "pip install -q bcrypt && python -c \"import bcrypt;print(bcrypt.hashpw(b'UjJelszo123', bcrypt.gensalt()).decode())\""
```
Majd:
```bash
docker compose exec db psql -U <POSTGRES_USER> -d <POSTGRES_DB> \
  -c "UPDATE \"Users\" SET \"PasswordHash\" = '<hash>' WHERE \"Email\" = 'admin@iskola.local';"
```

## Belenézés az adatbázisba
```bash
docker compose exec db psql -U <POSTGRES_USER> -d <POSTGRES_DB>
\dt                         -- táblák
SELECT "Email", "IsActive" FROM "Users";
\q
```
Éles adatokat kézzel csak indokolt esetben módosítsatok, és előtte készítsetek mentést.

## Ha semmi nem segít
1. `./scripts/backup.sh` (ha az adatbázis még fut)
2. `docker compose down && docker compose up -d --build`
3. Szóljatok a fejlesztőknek a naplóval együtt: `docker compose logs > hiba.log`
