import { useEffect, useState } from 'react'
import { api } from '../api.js'

const URES = { name: '', type: 'projektor', location: '', isAvailable: true, studentsCanBook: false }

export default function Devices({ user }) {
  const [eszkozok, setEszkozok] = useState([])
  const [szuro, setSzuro] = useState('')
  const [uj, setUj] = useState(URES)
  const [hiba, setHiba] = useState('')
  const admin = user.role === 'Admin'

  async function betoltes() {
    try {
      setEszkozok(await api('/devices'))
    } catch (err) {
      setHiba(err.message)
    }
  }

  useEffect(() => {
    betoltes()
  }, [])

  async function hozzaadas(e) {
    e.preventDefault()
    try {
      await api('/devices', { method: 'POST', body: uj })
      setUj(URES)
      betoltes()
    } catch (err) {
      setHiba(err.message)
    }
  }

  async function torles(id) {
    if (!confirm('Biztosan törlöd az eszközt?')) return
    await api(`/devices/${id}`, { method: 'DELETE' })
    betoltes()
  }

  const lista = eszkozok.filter(
    (d) => !szuro || d.name.toLowerCase().includes(szuro.toLowerCase()) || d.type.includes(szuro.toLowerCase()),
  )

  return (
    <section>
      <h2>Eszközök és termek</h2>
      {hiba && <p className="error">{hiba}</p>}
      <input placeholder="Keresés név vagy típus szerint…" value={szuro} onChange={(e) => setSzuro(e.target.value)} />

      <table>
        <thead>
          <tr>
            <th>Név</th>
            <th>Típus</th>
            <th>Hely</th>
            <th>Állapot</th>
            {admin && <th></th>}
          </tr>
        </thead>
        <tbody>
          {lista.map((d) => (
            <tr key={d.id}>
              <td>{d.name}</td>
              <td>{d.type}</td>
              <td>{d.location}</td>
              <td>{d.isAvailable ? 'Foglalható' : 'Javítás alatt'}</td>
              {admin && (
                <td>
                  <button className="danger" onClick={() => torles(d.id)}>Törlés</button>
                </td>
              )}
            </tr>
          ))}
        </tbody>
      </table>

      {admin && (
        <form onSubmit={hozzaadas} className="card">
          <h3>Új eszköz</h3>
          <input placeholder="Név" value={uj.name} onChange={(e) => setUj({ ...uj, name: e.target.value })} required />
          <select value={uj.type} onChange={(e) => setUj({ ...uj, type: e.target.value })}>
            <option value="projektor">projektor</option>
            <option value="laptop">laptop</option>
            <option value="terem">terem</option>
            <option value="egyéb">egyéb</option>
          </select>
          <input placeholder="Hely" value={uj.location} onChange={(e) => setUj({ ...uj, location: e.target.value })} />
          <label className="inline">
            <input
              type="checkbox"
              checked={uj.studentsCanBook}
              onChange={(e) => setUj({ ...uj, studentsCanBook: e.target.checked })}
            />
            Diák is foglalhatja
          </label>
          <button type="submit">Hozzáadás</button>
        </form>
      )}
    </section>
  )
}
