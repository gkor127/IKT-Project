import { useEffect, useState } from 'react'
import QRCode from 'qrcode'

// A QR-kód egy linket tartalmaz: telefonnal beolvasva megnyílik a rendszer,
// és rögtön a hibabejelentés jön fel az adott eszközzel.
export function qrLink(qrCode) {
  return `${window.location.origin}/?hiba=${encodeURIComponent(qrCode)}`
}

// Nyomtatható QR-címkék az eszközökre ragasztáshoz
export default function QrLabels({ eszkozok, onBack }) {
  const [kepek, setKepek] = useState({})

  useEffect(() => {
    let aktiv = true
    Promise.all(
      eszkozok
        .filter((d) => d.qrCode)
        .map(async (d) => [d.id, await QRCode.toDataURL(qrLink(d.qrCode), { width: 220, margin: 1 })]),
    ).then((parok) => aktiv && setKepek(Object.fromEntries(parok)))
    return () => {
      aktiv = false
    }
  }, [eszkozok])

  const nincsKod = eszkozok.filter((d) => !d.qrCode)

  return (
    <section>
      <div className="no-print">
        <button className="secondary" onClick={onBack}>
          ← Vissza
        </button>{' '}
        <button onClick={() => window.print()}>Nyomtatás</button>
        <p className="muted">
          {eszkozok.length} címke. Nyomtatás után vágd szét, és ragaszd az eszközökre. Telefonnal beolvasva azonnal hibát lehet bejelenteni.
        </p>
        {nincsKod.length > 0 && (
          <p className="error">
            {nincsKod.length} eszköznek még nincs QR-kódja ({nincsKod.map((d) => d.name).join(', ')}). Nyisd meg szerkesztésre és mentsd el, akkor kap.
          </p>
        )}
      </div>

      <div className="qr-grid">
        {eszkozok
          .filter((d) => d.qrCode)
          .map((d) => (
            <div key={d.id} className="qr-label">
              {kepek[d.id] ? <img src={kepek[d.id]} alt={`QR-kód: ${d.name}`} /> : <div className="qr-placeholder" />}
              <div className="qr-name">{d.name}</div>
              <div className="qr-meta">
                {d.serialNumber}
                {d.roomName ? ` · ${d.roomName}` : ''}
              </div>
              <div className="qr-hint">Hibás? Olvasd be!</div>
            </div>
          ))}
      </div>
    </section>
  )
}
