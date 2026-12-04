# 5. Monitorozás és naplók

## Uptime Kuma

A `docker-compose.yml` már tartalmazza, a `127.0.0.1:3001` porton fut, **csak a szerverről érhető el**.
A saját gépedről SSH tunnellel:
```bash
ssh -L 3001:127.0.0.1:3001 <felhasznalo>@<szerver-ip>
# majd böngészőben: http://localhost:3001
```

### Beállítás
1. Első megnyitáskor admin fiók létrehozása
2. Figyelők (Add New Monitor):

| Név | Típus | Cím | Intervallum |
|---|---|---|---|
| API health | HTTP(s) – Keyword | `https://proxy/api/health`, kulcsszó: `"ok"` | 60 mp |
| Weboldal | HTTP(s) | `https://proxy/` | 60 mp |
| Adatbázis | TCP Port | `db`, port `5432` | 60 mp |

- Mivel a Kuma ugyanabban a Docker-hálózatban fut, a konténerneveket (`proxy`, `db`) használhatja
- Saját CA / self-signed tanúsítványnál: **Ignore TLS/SSL error** bekapcsolva
- A `/api/health` akkor ad hibát (503), ha a backend fut, de az adatbázis nem érhető el

3. Értesítés (Notifications): e-mail (SMTP), Discord webhook vagy Telegram bot
4. Opcionális: Status Page, amit a tanárok is láthatnak

### Riasztás tesztelése (bemutatóhoz is jó)
```bash
docker compose stop backend     # 1-2 percen belül riasztás jön
docker compose start backend    # "UP" értesítés
```

## Naplók

Minden konténer a Docker naplójába ír (stdout):
```bash
docker compose logs --tail 100 backend
docker compose logs -f proxy          # nginx hozzáférési napló élőben
```

### Napló rotáció
Alapból a Docker naplói korlátlanul nőnek. A `server-setup.sh` ezt már beállítja; kézzel így néz ki a `/etc/docker/daemon.json`:
```json
{
  "log-driver": "json-file",
  "log-opts": { "max-size": "10m", "max-file": "5" }
}
```
```bash
sudo systemctl restart docker
docker compose up -d --force-recreate
```

## Erőforrások figyelése

A szerver saját naplói (Debian 13: journald):
```bash
sudo journalctl -u ssh --since today        # SSH belépések
sudo journalctl -u fail2ban --since today   # kitiltások
sudo journalctl -p err -b                   # hibák a legutóbbi indulás óta
```

Gyors ellenőrzés:
```bash
docker stats --no-stream   # konténerenként CPU, RAM
df -h                      # lemez – mentések miatt figyelni!
free -h
```

Opcionális bővítés: Prometheus + node-exporter + Grafana dashboard (CPU, RAM, lemez, hálózat).
Ha ezt csináljátok, külön `docker-compose.monitoring.yml` fájlba tegyétek, hogy ne keveredjen az alkalmazással.

## Ellenőrzés
- [ ] Mindhárom figyelő zöld
- [ ] A backend leállításakor jön értesítés
- [ ] Napló rotáció beállítva
