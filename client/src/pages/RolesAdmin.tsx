import { useState } from 'react';
import { memberRolesApi, rolesApi } from '../api';
import { ApiError } from '../api/errors';
import { ErrorBanner } from '../components/ErrorBanner';
import { useMembers, useRoles } from '../hooks/useData';
import type { MemberRole, Role } from '../types';
import { formatHebrewDate } from '../utils/hebrewDate';

const EMPTY_FORM = {
  name: '',
  minAge: 6,
  maxAge: '',
  minPeopleRequired: 1,
  requiresCertification: false,
  certificationValidMonths: '',
};

export function RolesAdmin() {
  const { roles, reload } = useRoles('');
  const { members } = useMembers('', 'child');
  const [form, setForm] = useState(EMPTY_FORM);
  const [editingId, setEditingId] = useState<number | null>(null);
  const [selectedRole, setSelectedRole] = useState<number | null>(null);
  const [certRows, setCertRows] = useState<MemberRole[]>([]);
  const [certMemberId, setCertMemberId] = useState<number | null>(null);
  const [certDate, setCertDate] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  function resetForm() {
    setForm(EMPTY_FORM);
    setEditingId(null);
  }

  async function saveRole() {
    setError(null);
    setSuccess(null);
    const body = {
      name: form.name,
      minAge: form.minAge,
      maxAge: form.maxAge === '' ? null : Number(form.maxAge),
      minPeopleRequired: form.minPeopleRequired,
      requiresCertification: form.requiresCertification,
      certificationValidMonths:
        form.requiresCertification && form.certificationValidMonths !== ''
          ? Number(form.certificationValidMonths)
          : null,
    };
    try {
      if (editingId === null) {
        await rolesApi.create(body);
        setSuccess('התפקיד נוצר');
      } else {
        await rolesApi.update(editingId, body);
        setSuccess('התפקיד עודכן');
      }
      resetForm();
      reload();
    } catch (err) {
      setError(err instanceof ApiError ? err.explanation : 'שגיאה בשמירת התפקיד');
    }
  }

  async function deleteRole(id: number) {
    setError(null);
    setSuccess(null);
    try {
      await rolesApi.remove(id);
      setSuccess('התפקיד נמחק');
      if (selectedRole === id) {
        setSelectedRole(null);
        setCertRows([]);
      }
      reload();
    } catch (err) {
      setError(err instanceof ApiError ? err.explanation : 'שגיאה במחיקת התפקיד');
    }
  }

  function startEdit(r: Role) {
    setEditingId(r.id);
    setForm({
      name: r.name,
      minAge: r.minAge,
      maxAge: r.maxAge === null ? '' : String(r.maxAge),
      minPeopleRequired: r.minPeopleRequired,
      requiresCertification: r.requiresCertification,
      certificationValidMonths:
        r.certificationValidMonths === null ? '' : String(r.certificationValidMonths),
    });
  }

  async function openRole(r: Role) {
    setSelectedRole(r.id);
    setError(null);
    try {
      setCertRows(await rolesApi.members(r.id));
    } catch (err) {
      setError(err instanceof ApiError ? err.explanation : 'שגיאה בטעינת המוסמכים');
    }
  }

  async function certify() {
    if (selectedRole === null) return;
    setError(null);
    setSuccess(null);
    if (certMemberId === null || !certDate) {
      setError('יש לבחור ילד ותאריך הסמכה');
      return;
    }
    try {
      await memberRolesApi.certify({
        memberId: certMemberId,
        roleId: selectedRole,
        certifiedOn: certDate,
      });
      setSuccess('ההסמכה נוספה');
      const role = roles.find((r) => r.id === selectedRole);
      if (role) await openRole(role);
    } catch (err) {
      setError(err instanceof ApiError ? err.explanation : 'שגיאה בהוספת ההסמכה');
    }
  }

  async function revoke(memberId: number) {
    if (selectedRole === null) return;
    setError(null);
    setSuccess(null);
    try {
      await memberRolesApi.revoke(memberId, selectedRole);
      setSuccess('ההסמכה בוטלה');
      const role = roles.find((r) => r.id === selectedRole);
      if (role) await openRole(role);
    } catch (err) {
      setError(err instanceof ApiError ? err.explanation : 'שגיאה בביטול ההסמכה');
    }
  }

  return (
    <div className="page">
      <h1>ניהול תפקידים והסמכות</h1>
      <ErrorBanner message={error} onClose={() => setError(null)} />
      {success && <div className="success-banner">{success}</div>}

      <div className="card">
        <h2>{editingId === null ? 'תפקיד חדש' : 'עריכת תפקיד'}</h2>
        <div className="form-grid">
          <label>
            שם תפקיד
            <input
              type="text"
              value={form.name}
              onChange={(e) => setForm({ ...form, name: e.target.value })}
            />
          </label>
          <label>
            גיל מינימלי
            <input
              type="number"
              value={form.minAge}
              onChange={(e) => setForm({ ...form, minAge: Number(e.target.value) })}
            />
          </label>
          <label>
            גיל מקסימלי (ריק = ללא הגבלה)
            <input
              type="number"
              value={form.maxAge}
              onChange={(e) => setForm({ ...form, maxAge: e.target.value })}
            />
          </label>
          <label>
            מספר נדרש
            <input
              type="number"
              value={form.minPeopleRequired}
              onChange={(e) => setForm({ ...form, minPeopleRequired: Number(e.target.value) })}
            />
          </label>
          <label className="checkbox">
            <input
              type="checkbox"
              checked={form.requiresCertification}
              onChange={(e) => setForm({ ...form, requiresCertification: e.target.checked })}
            />
            נדרשת הסמכה
          </label>
          {form.requiresCertification && (
            <label>
              תוקף הסמכה (חודשים)
              <input
                type="number"
                value={form.certificationValidMonths}
                onChange={(e) =>
                  setForm({ ...form, certificationValidMonths: e.target.value })
                }
              />
            </label>
          )}
        </div>
        <div className="row-actions">
          <button type="button" className="btn primary" onClick={saveRole}>
            {editingId === null ? 'צור תפקיד' : 'שמור שינוי'}
          </button>
          {editingId !== null && (
            <button type="button" className="btn" onClick={resetForm}>
              ביטול
            </button>
          )}
        </div>
      </div>

      <table className="data-table">
        <thead>
          <tr>
            <th>שם</th>
            <th>טווח גילים</th>
            <th>נדרש</th>
            <th>הסמכה</th>
            <th>תוקף (חודשים)</th>
            <th>פעולות</th>
          </tr>
        </thead>
        <tbody>
          {roles.map((r) => (
            <tr key={r.id}>
              <td>{r.name}</td>
              <td>
                {r.minAge}–{r.maxAge === null ? '∞' : r.maxAge}
              </td>
              <td>{r.minPeopleRequired}</td>
              <td>{r.requiresCertification ? 'כן' : 'לא'}</td>
              <td>{r.certificationValidMonths ?? '—'}</td>
              <td>
                <div className="row-actions">
                  <button type="button" className="btn" onClick={() => startEdit(r)}>
                    עריכה
                  </button>
                  <button type="button" className="btn" onClick={() => openRole(r)}>
                    מוסמכים
                  </button>
                  <button type="button" className="btn danger" onClick={() => deleteRole(r.id)}>
                    מחיקה
                  </button>
                </div>
              </td>
            </tr>
          ))}
        </tbody>
      </table>

      {selectedRole !== null && (
        <div className="card">
          <h2>מוסמכים לתפקיד</h2>
          <table className="data-table">
            <thead>
              <tr>
                <th>שם</th>
                <th>תאריך הסמכה</th>
                <th>תוקף עד</th>
                <th>סטטוס</th>
                <th>פעולה</th>
              </tr>
            </thead>
            <tbody>
              {certRows.length === 0 && (
                <tr>
                  <td colSpan={5} className="empty-cell">
                    אין מוסמכים
                  </td>
                </tr>
              )}
              {certRows.map((c) => (
                <tr key={`${c.memberId}-${c.roleId}`}>
                  <td>{c.memberName}</td>
                  <td>{formatHebrewDate(c.certifiedOn)}</td>
                  <td>{formatHebrewDate(c.expiresOn)}</td>
                  <td>
                    <span
                      className={
                        c.status === 'expired'
                          ? 'badge bad'
                          : c.status === 'expiring_soon'
                            ? 'badge warn'
                            : 'badge ok'
                      }
                    >
                      {c.status === 'expired'
                        ? 'פג תוקף'
                        : c.status === 'expiring_soon'
                          ? 'פג בקרוב'
                          : 'בתוקף'}
                    </span>
                  </td>
                  <td>
                    <button type="button" className="btn danger" onClick={() => revoke(c.memberId)}>
                      ביטול הסמכה
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>

          <h3>הוספת הסמכה</h3>
          <div className="form-grid">
            <label>
              ילד
              <select
                value={certMemberId ?? ''}
                onChange={(e) => setCertMemberId(e.target.value ? Number(e.target.value) : null)}
              >
                <option value="">בחר ילד</option>
                {members.map((m) => (
                  <option key={m.id} value={m.id}>
                    {m.fullName}
                  </option>
                ))}
              </select>
            </label>
            <label>
              תאריך הסמכה
              <input type="date" value={certDate} onChange={(e) => setCertDate(e.target.value)} />
            </label>
          </div>
          <button type="button" className="btn primary" onClick={certify}>
            הוסף הסמכה
          </button>
        </div>
      )}
    </div>
  );
}
