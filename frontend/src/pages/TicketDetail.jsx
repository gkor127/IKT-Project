import { useCallback, useEffect, useState } from 'react'
import { api, isAdmin } from '../api.js'
import { NEXT_STATUS, TICKET_PRIORITY, TICKET_STATUS, formatDate } from '../labels.js'

export default function TicketDetail({ id, user, onBack }) {
  const [jegy, setJegy] = useState(null)
  const [megjegyzes, setMegjegyzes] = useState('')
  const [hiba, setHiba] = useState('')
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
