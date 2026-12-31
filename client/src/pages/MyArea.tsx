import { useEffect, useState } from 'react';
import { assignmentsApi, rolesApi } from '../api';
import { ApiError } from '../api/errors';
import { ErrorBanner } from '../components/ErrorBanner';
import { Table } from '../components/Table';
import type { Column } from '../components/Table';
import { useAuth } from '../hooks/useAuth';
import type { Assignment, MemberRole } from '../types';
import { formatHebrewDate } from '../utils/hebrewDate';

export function MyArea() {
  const { user } = useAuth();
  const [assignments, setAssignments] = useState<Assignment[]>([]);
  const [roles, setRoles] = useState<MemberRole[]>([]);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!user) return;
    assignmentsApi
      .mine()
      .then(setAssignments)
      .catch((e: unknown) =>
        setError(e instanceof ApiError ? e.explanation : 'שגיאה בטעינת השיבוצים'),
      );

    rolesApi
      .list()
      .then(async (allRoles) => {
        const rows: MemberRole[] = [];
        for (const r of allRoles) {
          const members = await rolesApi.members(r.id);
          rows.push(...members.filter((m) => m.memberId === user.memberId));
        }
        setRoles(rows);
      })
      .catch(() => setRoles([]));
  }, [user]);

  const assignmentColumns: Column<Assignment>[] = [
    { key: 'date', header: 'תאריך', render: (a) => formatHebrewDate(a.slotDate) },
    { key: 'time', header: 'שעה', render: (a) => `${a.startTime}–${a.endTime}` },
    { key: 'role', header: 'תפקיד', render: (a) => a.roleName },
  ];

  return (
    <div className="page">
      <h1>האזור שלי</h1>
      <ErrorBanner message={error} onClose={() => setError(null)} />

      <div className="card">
        <h2>השיבוצים שלי</h2>
        <Table
          columns={assignmentColumns}
          rows={assignments}
          rowKey={(a) => a.id}
          emptyText="אין שיבוצים"
        />
      </div>

      <div className="card">
        <h2>התפקידים שלי</h2>
        <table className="data-table">
          <thead>
            <tr>
              <th>תפקיד</th>
              <th>תאריך הסמכה</th>
              <th>תוקף עד</th>
              <th>סטטוס</th>
            </tr>
          </thead>
          <tbody>
            {roles.length === 0 && (
              <tr>
                <td colSpan={4} className="empty-cell">
                  אין תפקידים
                </td>
              </tr>
            )}
            {roles.map((r) => (
              <tr key={`${r.memberId}-${r.roleId}`}>
                <td>{r.roleName}</td>
                <td>{formatHebrewDate(r.certifiedOn)}</td>
                <td>{formatHebrewDate(r.expiresOn)}</td>
                <td>
                  <span
                    className={
                      r.status === 'expired'
                        ? 'badge bad'
                        : r.status === 'expiring_soon'
                          ? 'badge warn'
                          : 'badge ok'
                    }
                  >
                    {r.status === 'expired'
                      ? 'פג תוקף'
                      : r.status === 'expiring_soon'
                        ? 'פג בקרוב'
                        : 'בתוקף'}
                  </span>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}
