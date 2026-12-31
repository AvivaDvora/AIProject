import { useEffect, useMemo, useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { assignmentsApi, slotsApi } from '../api';
import { ApiError } from '../api/errors';
import { Autocomplete } from '../components/Autocomplete';
import { ErrorBanner } from '../components/ErrorBanner';
import { useEligibility } from '../hooks/useData';
import type { Slot } from '../types';
import { formatHebrewDate } from '../utils/hebrewDate';

export function AssignmentForm() {
  const navigate = useNavigate();
  const [params] = useSearchParams();
  const initialSlot = params.get('slotId') ? Number(params.get('slotId')) : null;

  const [slotId, setSlotId] = useState<number | null>(initialSlot);
  const [slots, setSlots] = useState<Slot[]>([]);
  const [memberId, setMemberId] = useState<number | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const { rows, loading, reload } = useEligibility(slotId);

  useEffect(() => {
    slotsApi
      .list({})
      .then(setSlots)
      .catch(() => setSlots([]));
  }, []);

  const selectedSlot = slots.find((s) => s.id === slotId) ?? null;

  const eligible = useMemo(() => rows.filter((r) => r.eligible), [rows]);
  const rejected = useMemo(() => rows.filter((r) => !r.eligible), [rows]);

  async function onSubmit() {
    setError(null);
    if (slotId === null) {
      setError('יש לבחור משבצת');
      return;
    }
    if (memberId === null) {
      setError('יש לבחור ילד');
      return;
    }
    setBusy(true);
    try {
      await assignmentsApi.create({ slotId, memberId });
      navigate('/schedule');
    } catch (err) {
      if (err instanceof ApiError) setError(err.explanation);
      else setError('שגיאה בשיבוץ');
      reload();
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="page">
      <div className="page-head">
        <h1>טופס שיבוץ</h1>
        <button type="button" className="btn" onClick={() => navigate('/schedule')}>
          חזרה ללוח
        </button>
      </div>

      <ErrorBanner message={error} onClose={() => setError(null)} />

      <div className="card form-card">
        <label>
          משבצת
          <select
            value={slotId ?? ''}
            onChange={(e) => {
              setSlotId(e.target.value ? Number(e.target.value) : null);
              setMemberId(null);
            }}
          >
            <option value="">בחר משבצת</option>
            {slots.map((s) => (
              <option key={s.id} value={s.id}>
                {formatHebrewDate(s.slotDate)} {s.startTime}–{s.endTime} · {s.roleName}
              </option>
            ))}
          </select>
        </label>

        {selectedSlot && (
          <p className="muted">
            תאריך: {formatHebrewDate(selectedSlot.slotDate)} · שעה: {selectedSlot.startTime}–{selectedSlot.endTime} ·
            נדרש: {selectedSlot.minPeopleRequired} · משובץ: {selectedSlot.assignedCount}
          </p>
        )}

        <label>
          ילד
          <Autocomplete
            options={eligible.map((r) => ({ id: r.memberId, label: r.memberName }))}
            value={memberId}
            onChange={setMemberId}
            placeholder={slotId === null ? 'בחר משבצת קודם' : 'חפש ילד'}
            disabled={slotId === null}
          />
        </label>

        <button type="button" className="btn primary" onClick={onSubmit} disabled={busy}>
          {busy ? 'משבץ...' : 'שבץ'}
        </button>
      </div>

      {slotId !== null && (
        <div className="card">
          <h2>ילדים שאינם זכאים</h2>
          {loading && <p>טוען...</p>}
          {rejected.length === 0 && <p className="muted">אין ילדים שנפסלו</p>}
          <ul className="rejected-list">
            {rejected.map((r) => (
              <li key={r.memberId}>
                <strong>{r.memberName}</strong> — {r.reason ?? 'לא זכאי'}
              </li>
            ))}
          </ul>
        </div>
      )}
    </div>
  );
}
