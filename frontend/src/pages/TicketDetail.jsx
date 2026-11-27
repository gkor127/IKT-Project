import { useCallback, useEffect, useState } from 'react'
import { api, isAdmin, uploadPhoto } from '../api.js'
import { NEXT_STATUS, TICKET_PRIORITY, TICKET_STATUS, formatDate } from '../labels.js'

export default function TicketDetail({ id, user, onBack }) {
  const [jegy, setJegy] = useState(null)
  const [megjegyzes, setMegjegyzes] = useState('')
  const [hiba, setHiba] = useState('')
  const [fotoUrl, setFotoUrl] = useState(null)
  const admin = isAdmin(user)

  const betoltes = useCallback(async () => {
    try {
      setJegy(await api(`/tickets/${id}`))
    } catch (err) {
      setHiba(err.message)
    }
  }, [id])

  useEffect(() => {
    betoltes()
  }, [betoltes])

  // A kép védett (token kell hozzá), ezért fetch-csel töltjük le és objectURL-t készítünk
  useEffect(() => {
    if (!jegy?.hasPhoto) {
      setFotoUrl(null)
      return
    }
    let url
    let aktiv = true
    api(`/tickets/${id}/photo`, { blob: true })
      .then((b) => {
        url = URL.createObjectURL(b)
        if (aktiv) setFotoUrl(url)
      })
      .catch(() => aktiv && setFotoUrl(null))
    return () => {
      aktiv = false
      if (url) URL.revokeObjectURL(url)
    }
  }, [id, jegy])

  async function fotoFeltoltes(e) {
    const file = e.target.files[0]
    e.target.value = ''
    if (!file) return
    setHiba('')
    try {
      await uploadPhoto(id, file)
      betoltes()
    } catch (err) {
      setHiba(err.message)
    }
  }

  async function fotoTorles() {
    if (!window.confirm('Biztosan törlöd a fotót?')) return
    try {
      await api(`/tickets/${id}/photo`, { method: 'DELETE' })
      betoltes()
    } catch (err) {
      setHiba(err.message)
    }
  }

  async function statuszValtas(status) {
    setHiba('')
    try {
      await api(`/tickets/${id}/status`, { method: 'PATCH', body: { status, comment: megjegyzes || null } })
      setMegjegyzes('')
      betoltes()
    } catch (err) {
      setHiba(err.message)
    }
  }

  async function hozzaszolas(e) {
    e.preventDefault()
    setHiba('')
    try {
      await api(`/tickets/${id}/comments`, { method: 'POST', body: { content: megjegyzes } })
      setMegjegyzes('')
      betoltes()
    } catch (err) {
      setHiba(err.message)
    }
  }

  if (!jegy) return <p>{hiba || 'Betöltés…'}</p>

  return (
    <section>
      <button className="secondary" onClick={onBack}>
        ← Vissza a listához
      </button>
      <h2>
        #{jegy.id} – {jegy.title}
      </h2>

      <div className="card wide">
        <p>
          <b>Eszköz:</b> {jegy.deviceName}
        </p>
        <p>
          <b>Státusz:</b> <span className={`badge ${jegy.status}`}>{TICKET_STATUS[jegy.status]}</span> &nbsp;
          <b>Prioritás:</b> {TICKET_PRIORITY[jegy.priority]}
        </p>
        <p>
          <b>Bejelentő:</b> {jegy.reporterName} &nbsp; <b>Felelős:</b> {jegy.assigneeName ?? '–'}
        </p>
        <p>
          <b>Létrehozva:</b> {formatDate(jegy.createdAt)}
          {jegy.resolvedAt && (
            <>
              {' '}
              &nbsp; <b>Lezárva:</b> {formatDate(jegy.resolvedAt)}
            </>
          )}
        </p>
        <p className="description">{jegy.description}</p>

        {fotoUrl && (
          <a href={fotoUrl} target="_blank" rel="noreferrer">
            <img className="ticket-photo" src={fotoUrl} alt="A hibáról készült fotó" />
          </a>
        )}
        <div className="photo-actions">
          <label className="file-button">
            {jegy.hasPhoto ? 'Fotó cseréje' : 'Fotó hozzáadása'}
            <input type="file" accept="image/jpeg,image/png,image/webp" onChange={fotoFeltoltes} hidden />
          </label>
          {jegy.hasPhoto && (
            <button type="button" className="danger" onClick={fotoTorles}>
              Fotó törlése
            </button>
          )}
        </div>
      </div>

      <h3>Megjegyzések</h3>
      {jegy.comments.length === 0 && <p className="muted">Még nincs megjegyzés.</p>}
      <ul className="comments">
        {jegy.comments.map((c) => (
          <li key={c.id}>
            <div className="muted">
              {c.userName} · {formatDate(c.createdAt)}
            </div>
            {c.content}
          </li>
        ))}
      </ul>

      <form onSubmit={hozzaszolas} className="card wide">
        <textarea placeholder="Megjegyzés…" value={megjegyzes} onChange={(e) => setMegjegyzes(e.target.value)} />
        {hiba && <p className="error">{hiba}</p>}
        <button type="submit" disabled={!megjegyzes.trim()}>
          Megjegyzés küldése
        </button>
        {admin &&
          NEXT_STATUS[jegy.status].map((s) => (
            <button key={s} type="button" className="secondary" onClick={() => statuszValtas(s)}>
              → {TICKET_STATUS[s]}
            </button>
          ))}
        {admin && NEXT_STATUS[jegy.status].length > 0 && (
          <p className="muted">Státuszváltáskor a beírt szöveg megjegyzésként mentődik.</p>
        )}
      </form>
    </section>
  )
}
