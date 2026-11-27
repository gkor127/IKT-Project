import { useCallback, useEffect, useState } from 'react'
import { api, isAdmin, uploadPhoto } from '../api.js'
import { TICKET_PRIORITY, TICKET_STATUS, formatDate } from '../labels.js'
import TicketDetail from './TicketDetail.jsx'

const URES = { deviceId: '', title: '', description: '', priority: 'Medium' }

export default function Tickets({ user, qrKod, onQrFeldolgozva }) {
  const [eszkozok, setEszkozok] = useState([])
  const [jegyek, setJegyek] = useState([])
  const [statuszSzuro, setStatuszSzuro] = useState('')
  const [urlap, setUrlap] = useState(URES)
  const [nyitottId, setNyitottId] = useState(null)
  const [foto, setFoto] = useState(null)
  const [fotoKulcs, setFotoKulcs] = useState(0)
  const [qrInfo, setQrInfo] = useState('')
  const [hiba, setHiba] = useState('')
  const admin = isAdmin(user)

  const betoltes = useCallback(async () => {
    try {
      setJegyek(await api(`/tickets${statuszSzuro ? `?status=${statuszSzuro}` : ''}`))
    } catch (err) {
      setHiba(err.message)
    }
  }, [statuszSzuro])

  useEffect(() => {
    api('/devices').then(setEszkozok).catch((err) => setHiba(err.message))
  }, [])

  useEffect(() => {
    betoltes()
  }, [betoltes])

  // QR-kód beolvasása után: az eszköz kiválasztása a bejelentő űrlapon
  useEffect(() => {
    if (!qrKod) return
    api(`/devices/by-qr/${encodeURIComponent(qrKod)}`)
      .then((d) => {
        setUrlap((u) => ({ ...u, deviceId: String(d.id) }))
        setQrInfo(`QR-kód beolvasva: ${d.name} (${d.serialNumber}). Írd le, mi a hiba!`)
      })
      .catch(() => setHiba('A beolvasott QR-kódhoz nem tartozik eszköz.'))
      .finally(() => onQrFeldolgozva?.())
  }, [qrKod, onQrFeldolgozva])

  async function bejelentes(e) {
    e.preventDefault()
    setHiba('')
    try {
      const { id } = await api('/tickets', { method: 'POST', body: { ...urlap, deviceId: Number(urlap.deviceId) } })
      if (foto) {
        try {
          await uploadPhoto(id, foto)
        } catch (err) {
          setHiba(`A jegy létrejött, de a fotó feltöltése nem sikerült: ${err.message}`)
        }
      }
      setUrlap(URES)
      setQrInfo('')
      setFoto(null)
      setFotoKulcs((k) => k + 1)
      betoltes()
    } catch (err) {
      setHiba(err.message)
    }
  }

  if (nyitottId)
    return (
      <TicketDetail
        id={nyitottId}
        user={user}
        onBack={() => {
          setNyitottId(null)
          betoltes()
        }}
      />
    )

  return (
    <section>
      <h2>Hibajegyek</h2>

      <form onSubmit={bejelentes} className="card">
        <h3>Hiba bejelentése</h3>
        {qrInfo && <p className="success">{qrInfo}</p>}
        <select value={urlap.deviceId} onChange={(e) => setUrlap({ ...urlap, deviceId: e.target.value })} required>
          <option value="">Melyik eszköz?</option>
          {eszkozok.map((d) => (
            <option key={d.id} value={d.id}>
              {d.name} ({d.serialNumber})
            </option>
          ))}
        </select>
        <input placeholder="Rövid cím (pl. Nem kapcsol be)" value={urlap.title} onChange={(e) => setUrlap({ ...urlap, title: e.target.value })} required minLength={3} />
        <textarea
          placeholder="Mi a hiba pontosan? (legalább 5 karakter)"
          value={urlap.description}
          onChange={(e) => setUrlap({ ...urlap, description: e.target.value })}
          required
          minLength={5}
        />
        <select value={urlap.priority} onChange={(e) => setUrlap({ ...urlap, priority: e.target.value })}>
          {Object.entries(TICKET_PRIORITY).map(([k, v]) => (
            <option key={k} value={k}>
              {v}
            </option>
          ))}
        </select>
        <label>
          Fotó (nem kötelező, JPG/PNG/WEBP, max. 5 MB)
          <input key={fotoKulcs} type="file" accept="image/jpeg,image/png,image/webp" capture="environment" onChange={(e) => setFoto(e.target.files[0] ?? null)} />
        </label>
        {hiba && <p className="error">{hiba}</p>}
        <button type="submit">Bejelentés</button>
      </form>

      <select className="narrow" value={statuszSzuro} onChange={(e) => setStatuszSzuro(e.target.value)}>
        <option value="">Minden státusz</option>
        {Object.entries(TICKET_STATUS).map(([k, v]) => (
          <option key={k} value={k}>
            {v}
          </option>
        ))}
      </select>

      <table>
        <thead>
          <tr>
            <th>#</th>
            <th>Cím</th>
            <th>Eszköz</th>
            <th>Prioritás</th>
            <th>Státusz</th>
            {admin && <th>Bejelentő</th>}
            {admin && <th>Felelős</th>}
            <th>Létrehozva</th>
          </tr>
        </thead>
        <tbody>
          {jegyek.map((t) => (
            <tr key={t.id} className="clickable" onClick={() => setNyitottId(t.id)}>
              <td>{t.id}</td>
              <td>{t.title}</td>
              <td>{t.deviceName}</td>
              <td>{TICKET_PRIORITY[t.priority]}</td>
              <td>
                <span className={`badge ${t.status}`}>{TICKET_STATUS[t.status]}</span>
              </td>
              {admin && <td>{t.reporterName}</td>}
              {admin && <td>{t.assigneeName ?? '–'}</td>}
              <td>{formatDate(t.createdAt)}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </section>
  )
}
