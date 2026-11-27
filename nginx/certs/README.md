# Tanúsítványok

Ide kerül a `server.crt` és a `server.key` (ezek NEM kerülnek a Gitbe).

## Belső hálóra (self-signed), teszteléshez

```bash
openssl req -x509 -nodes -days 365 -newkey rsa:2048 \
  -keyout server.key -out server.crt \
  -subj "/CN=foglalo.iskola.local"
```

## Nyilvános domainre

Használjatok Let's Encryptet (certbot), és a kapott fájlokat másoljátok ide, vagy mountoljátok be.
