import { useCallback, useState } from 'react'
import FullCalendar from '@fullcalendar/react'
import dayGridPlugin from '@fullcalendar/daygrid'
import timeGridPlugin from '@fullcalendar/timegrid'
import interactionPlugin from '@fullcalendar/interaction'
import huLocale from '@fullcalendar/core/locales/hu'
import { api } from '../api.js'

// Naptárnézet: a látható időszak foglalásait tölti be.
// Időszak kijelölésével (húzással) előtölthető az új foglalás űrlapja.
export default function BookingCalendar({ szuro, frissites, onSelect, onError }) {
  const [esemenyek, setEsemenyek] = useState([])

  const betoltes = useCallback(
    async (info) => {
      const params = new URLSearchParams({ from: info.startStr, to: info.endStr })
      if (szuro?.deviceId) params.set('deviceId', szuro.deviceId)
      if (szuro?.roomId) params.set('roomId', szuro.roomId)
      try {
        const lista = await api(`/bookings?${params}`)
        setEsemenyek(
          lista.map((b) => ({
            id: String(b.id),
            title: `${b.targetName} – ${b.userName}`,
            start: b.startTime,
            end: b.endTime,
            classNames: [b.roomId ? 'ev-room' : 'ev-device'],
          })),
        )
      } catch (err) {
        onError?.(err.message)
      }
    },
    // a frissites számláló változása újratölti a naptárat (új foglalás / lemondás után)
    // eslint-disable-next-line react-hooks/exhaustive-deps
    [szuro?.deviceId, szuro?.roomId, frissites],
  )

  return (
    <div className="card wide calendar">
      <FullCalendar
        key={`${szuro?.deviceId ?? ''}-${szuro?.roomId ?? ''}-${frissites}`}
        plugins={[dayGridPlugin, timeGridPlugin, interactionPlugin]}
        initialView="timeGridWeek"
        locale={huLocale}
        headerToolbar={{ left: 'prev,next today', center: 'title', right: 'dayGridMonth,timeGridWeek,timeGridDay' }}
        slotMinTime="07:00:00"
        slotMaxTime="20:00:00"
        allDaySlot={false}
        height="auto"
        selectable
        selectMirror
        events={esemenyek}
        datesSet={betoltes}
        select={(info) => onSelect?.(info.start, info.end)}
      />
    </div>
  )
}
