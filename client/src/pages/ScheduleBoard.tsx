import { useMemo, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { assignmentsApi, slotsApi } from '../api';
import { ApiError } from '../api/errors';
import { ErrorBanner } from '../components/ErrorBanner';
import { Table } from '../components/Table';
import type { Column } from '../components/Table';
import { useRoles } from '../hooks/useData';
import { useSlots } from '../hooks/useData';
import type { Slot } from '../types';
import { formatHebrewDate } from '../utils/hebrewDate';

export function ScheduleBoard() {
  const navigate = useNavigate();
  const [date, setDate] = useState('');
  const [roleId, setRoleId] = useState<number | undefined>(undefined);
  const [onlyMissing, setOnlyMissing] = useState(false);
  const [search, setSearch] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  const { roles } = useRoles('');
  const { slots, loading, reload } = useSlots({ date: date || undefined, roleId, onlyMissing });

  const filtered = useMemo(() => {
    const q = search.trim();
    if (!q) return slots;
    return slots.filter(
      (s) =>
        s.roleName.includes(q) ||
        s.assignedMembers.some((m) => m.memberName.includes(q)),
    );
  }, [slots, search]);

  async function cancelAssignment(assignmentId: number) {
    setError(null);
    setSuccess(null);
    try {
      await assignmentsApi.remove(assignmentId);
      setSuccess('השיבוץ בוטל');
      reload();
    } catch (err) {
      setError(err instanceof ApiError ? err.explanation : 'שגיאה בביטול השיבוץ');
    }
  }

  async function deleteSlot(slotId: number) {
    setError(null);
    setSuccess(null);
    try {
      await slotsApi.remove(slotId);
      setSuccess('המשבצת נמחקה');
      reload();
    } catch (err) {
      setError(err instanceof ApiError ? err.explanation : 'שגיאה במחיקת המשבצת');
    }
  }

  const columns: Column<Slot>[] = [
    { key: 'date', header: 'תאריך', render: (s) => formatHebrewDate(s.slotDate) },
    { key: 'time', header: 'שעה', render: (s) => `${s.startTime}–${s.endTime}` },
    { key: 'role', header: 'תפקיד', render: (s) => s.roleName },
    { key: 'required', header: 'נדרש', render: (s) => s.minPeopleRequired },
    { key: 'assigned', header: 'משובץ', render: (s) => s.assignedCount },
    {
      key: 'missing',
      header: 'חסר',
      render: (s) => Math.max(0, s.minPeopleRequired - s.assignedCount),
    },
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
              <button
                type="button"
                className="chip-x"
                title="ביטול שיבוץ"
                onClick={() => cancelAssignment(m.assignmentId)}
              >
                ×
              </button>
            </span>
          ))}
        </div>
      ),
    },
    {
      key: 'actions',
      header: 'פעולות',
      render: (s) => (
        <div className="row-actions">
          <button type="button" className="btn" onClick={() => navigate(`/assign?slotId=${s.id}`)}>
            שיבוץ
          </button>
          <button type="button" className="btn danger" onClick={() => deleteSlot(s.id)}>
            מחיקה
          </button>
        </div>
      ),
    },
  ];

  return (
    <div className="page">
      <div className="page-head">
        <h1>לוח סידור</h1>
        <button type="button" className="btn primary" onClick={() => navigate('/slots/new')}>
          משבצת חדשה
        </button>
      </div>

      <ErrorBanner message={error} onClose={() => setError(null)} />
      {success && <div className="success-banner">{success}</div>}

      <div className="stats-grid" aria-label="סיכום המשבצות">
        <div className="stat-card">
          <div><strong>{slots.length}</strong><span>משבצות</span></div>
          <span className="stat-icon green">◷</span>
        </div>
        <div className="stat-card">
          <div><strong>{slots.filter((s) => s.assignedCount >= s.minPeopleRequired).length}</strong><span>משבצות מלאות</span></div>
          <span className="stat-icon blue">✓</span>
        </div>
        <div className="stat-card">
          <div><strong>{slots.filter((s) => s.assignedCount < s.minPeopleRequired).length}</strong><span>דורשות שיבוץ</span></div>
          <span className="stat-icon orange">!</span>
        </div>
      </div>

      <div className="filters card">
        <label>
          חיפוש
          <input
            type="text"
            placeholder="שם תפקיד או שם ילד"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
          />
        </label>
        <label>
          תאריך
          <input type="date" value={date} onChange={(e) => setDate(e.target.value)} />
        </label>
        <label>
          תפקיד
          <select
            value={roleId ?? ''}
            onChange={(e) => setRoleId(e.target.value ? Number(e.target.value) : undefined)}
          >
            <option value="">הכל</option>
            {roles.map((r) => (
              <option key={r.id} value={r.id}>
                {r.name}
              </option>
            ))}
          </select>
        </label>
        <label className="checkbox">
          <input
            type="checkbox"
            checked={onlyMissing}
            onChange={(e) => setOnlyMissing(e.target.checked)}
          />
          רק משבצות חסרות
        </label>
      </div>

      {loading ? <p>טוען...</p> : <Table columns={columns} rows={filtered} rowKey={(s) => s.id} />}
    </div>
  );
}
