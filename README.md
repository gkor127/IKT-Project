# IKT-Project – Eszközfoglaló és hibabejelentő rendszer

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
