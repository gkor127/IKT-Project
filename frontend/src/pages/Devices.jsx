import { useCallback, useEffect, useState } from 'react'
import { api, isAdmin } from '../api.js'
import { DEVICE_STATUS } from '../labels.js'
import QrLabels from './QrLabels.jsx'

const URES = { name: '', type: 'projektor', serialNumber: '', roomId: '', status: 'Available', studentBookable: false }

export default function Devices({ user }) {
  const [eszkozok, setEszkozok] = useState([])
  const [termek, setTermek] = useState([])
  const [szuro, setSzuro] = useState('')
  const [urlap, setUrlap] = useState(URES)
  const [szerkesztettId, setSzerkesztettId] = useState(null)
  const [hiba, setHiba] = useState('')
  const [qrLista, setQrLista] = useState(null)
  const admin = isAdmin(user)

  const betoltes = useCallback(async () => {
    try {
      const [d, r] = await Promise.all([api('/devices'), api('/rooms')])
      setEszkozok(d)
      setTermek(r)
    } catch (err) {
      setHiba(err.message)
    }
  }, [])

  useEffect(() => {
    betoltes()
  }, [betoltes])

  function szerkesztes(d) {
    setSzerkesztettId(d.id)
    setUrlap({
      name: d.name,
      type: d.type,
      serialNumber: d.serialNumber,
      roomId: d.roomId ?? '',
      status: d.status,
      studentBookable: d.studentBookable,
    })
  }

  function megse() {
    setSzerkesztettId(null)
    setUrlap(URES)
  }

  async function mentes(e) {
    e.preventDefault()
    setHiba('')
    const body = { ...urlap, roomId: urlap.roomId ? Number(urlap.roomId) : null }
    try {
      if (szerkesztettId) await api(`/devices/${szerkesztettId}`, { method: 'PUT', body })
      else await api('/devices', { method: 'POST', body })
      megse()
      betoltes()
    } catch (err) {
      setHiba(err.message)
    }
  }

  async function torles(id) {
    if (!window.confirm('Biztosan törlöd az eszközt? A foglalásai és hibajegyei is törlődnek.')) return
    try {
      await api(`/devices/${id}`, { method: 'DELETE' })
      betoltes()
    } catch (err) {
      setHiba(err.message)
    }
  }

  const keresett = szuro.toLowerCase()
  const lista = eszkozok.filter(
    (d) =>
      !keresett ||
      d.name.toLowerCase().includes(keresett) ||
      d.type.toLowerCase().includes(keresett) ||
      d.serialNumber.toLowerCase().includes(keresett),
  )

  if (qrLista) return <QrLabels eszkozok={qrLista} onBack={() => setQrLista(null)} />

  return (
    <section>
      <h2>Eszközök</h2>
      {admin && (
        <button className="secondary" onClick={() => setQrLista(lista)}>
          QR-címkék nyomtatása ({lista.length} eszköz)
        </button>
      )}
      {hiba && <p className="error">{hiba}</p>}
      <input placeholder="Keresés név, típus vagy sorozatszám szerint…" value={szuro} onChange={(e) => setSzuro(e.target.value)} />

      <table>
        <thead>
          <tr>
            <th>Név</th>
            <th>Típus</th>
            <th>Sorozatszám</th>
            <th>Hely</th>
            <th>Állapot</th>
            <th>Diák foglalhatja</th>
            {admin && <th></th>}
          </tr>
        </thead>
        <tbody>
          {lista.map((d) => (
            <tr key={d.id}>
              <td>{d.name}</td>
              <td>{d.type}</td>
              <td>{d.serialNumber}</td>
              <td>{d.roomName ?? '–'}</td>
              <td>
                <span className={`badge ${d.status}`}>{DEVICE_STATUS[d.status]}</span>
              </td>
              <td>{d.studentBookable ? 'igen' : 'nem'}</td>
              {admin && (
                <td className="actions">
                  <button onClick={() => szerkesztes(d)}>Szerkesztés</button>
                  <button className="secondary" onClick={() => setQrLista([d])}>QR</button>
                  <button className="danger" onClick={() => torles(d.id)}>Törlés</button>
                </td>
              )}
            </tr>
          ))}
        </tbody>
      </table>

      {admin && (
        <form onSubmit={mentes} className="card">
          <h3>{szerkesztettId ? 'Eszköz szerkesztése' : 'Új eszköz'}</h3>
          <input placeholder="Név" value={urlap.name} onChange={(e) => setUrlap({ ...urlap, name: e.target.value })} required />
          <input
            placeholder="Típus (pl. projektor, laptop)"
            value={urlap.type}
            onChange={(e) => setUrlap({ ...urlap, type: e.target.value })}
            required
          />
          <input
            placeholder="Sorozatszám"
            value={urlap.serialNumber}
            onChange={(e) => setUrlap({ ...urlap, serialNumber: e.target.value })}
            required
          />
          <select value={urlap.roomId} onChange={(e) => setUrlap({ ...urlap, roomId: e.target.value })}>
            <option value="">Nincs terem (pl. szertár)</option>
            {termek.map((r) => (
              <option key={r.id} value={r.id}>
                {r.name} ({r.building})
              </option>
            ))}
          </select>
          <select value={urlap.status} onChange={(e) => setUrlap({ ...urlap, status: e.target.value })}>
            {Object.entries(DEVICE_STATUS).map(([k, v]) => (
              <option key={k} value={k}>
                {v}
              </option>
            ))}
          </select>
          <label className="inline">
            <input
              type="checkbox"
              checked={urlap.studentBookable}
              onChange={(e) => setUrlap({ ...urlap, studentBookable: e.target.checked })}
            />
            Diák is foglalhatja
          </label>
          <button type="submit">{szerkesztettId ? 'Mentés' : 'Hozzáadás'}</button>
          {szerkesztettId && (
            <button type="button" className="secondary" onClick={megse}>
              Mégse
            </button>
          )}
        </form>
      )}
    </section>
  )
}
