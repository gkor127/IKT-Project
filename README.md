# Eszközfoglaló és hibabejelentő rendszer

IKT projekt: iskolai eszközök és termek foglalása, valamint hibajegyek kezelése.
A részletes leírás a [`docs/projektdokumentacio.txt`](docs/projektdokumentacio.txt) fájlban van.

**Üzemeltetőknek (hálózatosoknak):** a teljes telepítési, mentési és monitorozási útmutató az [`uzemeltetes/`](uzemeltetes/README.md) mappában van.

## Adatbázis-diagram

- Szerkeszthető draw.io forrás: [docs/db-diagram.drawio](docs/db-diagram.drawio) (app.diagrams.net → Fájl → Megnyitás)

```mermaid
erDiagram
    Roles ||--o{ Users : "szerepkor"
    Users ||--o{ Bookings : "foglal"
    Rooms |o--o{ Devices : "helye"
    Devices |o--o{ Bookings : "foglalt eszkoz"
    Rooms |o--o{ Bookings : "foglalt terem"
    Devices ||--o{ Tickets : "hibas eszkoz"
    Users ||--o{ Tickets : "bejelento"
    Users |o--o{ Tickets : "felelos"
    Tickets ||--o{ TicketComments : "megjegyzesek"
    Users ||--o{ TicketComments : "irta"
    Roles {
        int Id PK
        varchar Name UK
    }
    Users {
        int Id PK
        varchar FullName
        varchar Email UK
        varchar PasswordHash
        int RoleId FK
        bool IsActive
        datetime CreatedAt
    }
    Rooms {
        int Id PK
        varchar Name
        varchar Building
        int Floor
        int Capacity
        bool IsBookable
    }
    Devices {
        int Id PK
        varchar Name
        varchar Type
        varchar SerialNumber UK
        int RoomId FK "NULL"
        varchar Status
        bool StudentBookable
        varchar QrCode "NULL"
    }
    Bookings {
        int Id PK
        int UserId FK
        int DeviceId FK "NULL"
        int RoomId FK "NULL"
        datetime StartTime
        datetime EndTime
        varchar Status
        text Note "NULL"
        datetime CreatedAt
    }
    Tickets {
        int Id PK
        int DeviceId FK
        int ReporterId FK
        int AssigneeId FK "NULL"
        varchar Title
        text Description
        varchar Priority
        varchar Status
        varchar PhotoPath "NULL"
        datetime CreatedAt
        datetime ResolvedAt "NULL"
    }
    TicketComments {
        int Id PK
        int TicketId FK
        int UserId FK
        text Content
        datetime CreatedAt
    }
```

### Szabályok
- **Bookings**: a `DeviceId` és a `RoomId` közül pontosan az egyik kitöltött (CHECK); ugyanarra az eszközre/teremre átfedő időszakban nem lehet két aktív foglalás.
- **Tickets.ReporterId** = bejelentő, **Tickets.AssigneeId** = a jegyet intéző admin (NULL, amíg nincs kiosztva).
- **Tickets.Status**: Új → Folyamatban → Megoldva / Elutasítva
- **Tickets.Priority**: Alacsony / Közepes / Magas
- **Roles**: Diák, Tanár, Admin

## Szerkezet

```
backend/                 ASP.NET Core 8 Web API (C#)
  EszkozFoglalo.Api/     API: modellek, controllerek, szolgáltatások
  EszkozFoglalo.Tests/   xUnit tesztek
frontend/                React (Vite) felület
nginx/                   Reverse proxy konfiguráció, HTTPS
scripts/                 Szerverbeállítás, mentés, visszaállítás, füstteszt
uzemeltetes/             Üzemeltetői dokumentáció
.github/workflows/       CI (build, teszt, e2e) és EF migráció generálás
docs/                    Projektdokumentáció
docker-compose.yml       A teljes rendszer egy paranccsal
```

## Indítás (szerveren, Dockerrel)

```bash
cp .env.example .env          # majd írd át az értékeket!
cd nginx/certs && openssl req -x509 -nodes -days 365 -newkey rsa:2048 \
  -keyout server.key -out server.crt -subj "/CN=foglalo.iskola.local" && cd ../..
docker compose up -d --build
```

- Weboldal: `https://<szerver-ip>`
- API dokumentáció (Swagger): `https://<szerver-ip>/api/swagger`
- Állapot: `https://<szerver-ip>/api/health`
- Monitorozás (Uptime Kuma): `http://127.0.0.1:3001` a szerverről (vagy SSH tunnellel)

Első bejelentkezés: a `.env`-ben megadott `ADMIN_EMAIL` / `ADMIN_PASSWORD`.

## Fejlesztés helyben

Backend (kell hozzá egy futó PostgreSQL):

```bash
cd backend/EszkozFoglalo.Api
export DB_CONNECTION="Host=localhost;Database=eszkozfoglalo;Username=postgres;Password=postgres"
export JWT_SECRET="fejlesztoi-titok-legalabb-32-karakter-hosszu"
dotnet run --urls http://localhost:8080
```

E-mailek kipróbálása helyben (Mailpit, http://localhost:8025): `docker compose -f docker-compose.yml -f docker-compose.mailtest.yml up -d`

Gyors adatbázis fejlesztéshez:
`docker run -d -p 5432:5432 -e POSTGRES_PASSWORD=postgres -e POSTGRES_DB=eszkozfoglalo postgres:16-alpine`

Frontend:

```bash
cd frontend
npm install
npm run dev      # http://localhost:5173, az /api kéréseket a 8080-as portra küldi
```

Tesztek:

```bash
cd backend && dotnet test
```

## Mentés és visszaállítás

```bash
./scripts/backup.sh                                   # kézi mentés
./scripts/restore.sh /var/backups/eszkozfoglalo/<fájl>.sql.gz
```

Napi automatikus mentés cronból: ld. a `scripts/backup.sh` elejét.

## Kész funkciók

- Bejelentkezés JWT-vel, szerepkörök (Diák / Tanár / Admin), saját jelszó módosítása
- Termek és eszközök kezelése (admin), sorozatszám, állapot
- QR-címkék nyomtatása az eszközökre; telefonnal beolvasva azonnal hibabejelentés nyílik az adott eszközzel
- Foglalás eszközre vagy teremre, ütközésvizsgálattal; naptár- és listanézet; lemondás
- Hibajegyek: cím, prioritás, felelős, megjegyzések, fotó (JPG/PNG/WEBP, max. 5 MB), státuszváltás (Új → Folyamatban → Megoldva/Elutasítva)
- Felhasználókezelés (admin): létrehozás, szerepkör, letiltás, jelszó-visszaállítás
- E-mail értesítések: foglalás, lemondás, új jegy, státuszváltás, megjegyzés (SMTP, ld. `uzemeltetes/08-email.md`)
- Statisztika (admin): legtöbbet foglalt / leggyakrabban hibás eszközök, nyitott jegyek, átlagos megoldási idő
- EF Core migrációk, `/api/health`, Swagger
- Docker Compose, nginx HTTPS-sel, mentési szkriptek, füstteszt
- CI: build, unit tesztek, és a teljes rendszer füsttesztje minden pushra

## Adatbázis-migráció (fejlesztőknek)

Ha módosul a modell (`Models/Entities.cs`), új migráció kell:

- Helyben: `cd backend/EszkozFoglalo.Api && dotnet ef migrations add <Nev> --output-dir Data/Migrations`
- Vagy GitHubon: Actions → „EF migráció” → Run workflow → név. Az eredmény a `migration/<Nev>` ágra kerül, azt kell beolvasztani.

## Következő lépések (TODO)

- [ ] Fejlesztők: LDAP/AD bejelentkezés (az üzemeltetőkkel közösen)
- [ ] Üzemeltetők: ld. [`uzemeltetes/atadasi-checklist.md`](uzemeltetes/atadasi-checklist.md)
