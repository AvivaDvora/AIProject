import { useMemo, useState } from 'react';
import { useSlots } from '../hooks/useData';
import { ErrorBanner } from '../components/ErrorBanner';
import { Table } from '../components/Table';
import type { Column } from '../components/Table';
import type { Slot } from '../types';
import { formatHebrewDate } from '../utils/hebrewDate';

function todayIso(): string {
  const d = new Date();
  const y = d.getFullYear();
  const m = String(d.getMonth() + 1).padStart(2, '0');
  const day = String(d.getDate()).padStart(2, '0');
  return `${y}-${m}-${day}`;
}

/** Read-only day board: today's slots and assignments, no editing. */
export function GuestBoard() {
  const [date, setDate] = useState(todayIso());
  const { slots, loading, error } = useSlots({ date: date || undefined });

  const columns: Column<Slot>[] = useMemo(
    () => [
      { key: 'time', header: 'שעה', render: (s) => `${s.startTime}–${s.endTime}` },
      { key: 'role', header: 'תפקיד', render: (s) => s.roleName },
      { key: 'required', header: 'נדרש', render: (s) => s.minPeopleRequired },
      { key: 'assigned', header: 'משובץ', render: (s) => s.assignedCount },
      {
        key: 'coverage',
        header: 'כיסוי',
        render: (s) => {
          const ok = s.assignedCount >= s.minPeopleRequired;
          return <span className={ok ? 'badge ok' : 'badge bad'}>{ok ? 'מלא' : 'חסר'}</span>;
        },
      },
      {
        key: 'members',
        header: 'משובצים',
        render: (s) => (
          <div className="chip-list">
            {s.assignedMembers.length === 0 && <span className="muted">אין</span>}
            {s.assignedMembers.map((m) => (
              <span key={m.assignmentId} className="chip">
                {m.memberName}
              </span>
            ))}
          </div>
        ),
      },
    ],
    [],
  );

  return (
    <div className="page">
      <div className="page-head">
        <h1>לוח שעות — {formatHebrewDate(date)}</h1>
      </div>

      <ErrorBanner message={error} />

      <div className="filters card">
        <label>
          תאריך
          <input type="date" value={date} onChange={(e) => setDate(e.target.value)} />
        </label>
      </div>

      {loading ? (
        <p>טוען...</p>
      ) : (
        <Table columns={columns} rows={slots} rowKey={(s) => s.id} emptyText="אין משבצות ליום זה" />
      )}
    </div>
  );
}
