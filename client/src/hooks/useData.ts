import { useCallback, useEffect, useState } from 'react';
import { assignmentsApi, membersApi, rolesApi, slotsApi } from '../api';
import { ApiError } from '../api/errors';
import type { Assignment, Coverage, Eligibility, Member, Role, Slot } from '../types';

function toMessage(e: unknown): string {
  if (e instanceof ApiError) return e.explanation;
  return 'שגיאה בטעינת הנתונים';
}

export function useMembers(search: string, type: string) {
  const [members, setMembers] = useState<Member[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const reload = useCallback(() => {
    setLoading(true);
    setError(null);
    membersApi
      .list({ search, type: type || undefined, page: 1, pageSize: 100 })
      .then((res) => setMembers(res.items))
      .catch((e: unknown) => setError(toMessage(e)))
      .finally(() => setLoading(false));
  }, [search, type]);

  useEffect(() => {
    reload();
  }, [reload]);

  return { members, loading, error, reload };
}

export function useRoles(search: string) {
  const [roles, setRoles] = useState<Role[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const reload = useCallback(() => {
    setLoading(true);
    setError(null);
    rolesApi
      .list(search || undefined)
      .then(setRoles)
      .catch((e: unknown) => setError(toMessage(e)))
      .finally(() => setLoading(false));
  }, [search]);

  useEffect(() => {
    reload();
  }, [reload]);

  return { roles, loading, error, reload };
}

export function useSlots(params: { date?: string; roleId?: number; onlyMissing?: boolean }) {
  const [slots, setSlots] = useState<Slot[]>([]);
  const [coverage, setCoverage] = useState<Coverage[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const { date, roleId, onlyMissing } = params;

  const reload = useCallback(() => {
    setLoading(true);
    setError(null);
    Promise.all([
      slotsApi.list({ date: date || undefined, roleId, onlyMissing }),
      slotsApi.coverage(date || undefined),
    ])
      .then(([s, c]) => {
        setSlots(s);
        setCoverage(c);
      })
      .catch((e: unknown) => setError(toMessage(e)))
      .finally(() => setLoading(false));
  }, [date, roleId, onlyMissing]);

  useEffect(() => {
    reload();
  }, [reload]);

  return { slots, coverage, loading, error, reload };
}

export function useAssignments(slotId?: number) {
  const [assignments, setAssignments] = useState<Assignment[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const reload = useCallback(() => {
    setLoading(true);
    setError(null);
    assignmentsApi
      .list({ slotId })
      .then(setAssignments)
      .catch((e: unknown) => setError(toMessage(e)))
      .finally(() => setLoading(false));
  }, [slotId]);

  useEffect(() => {
    reload();
  }, [reload]);

  return { assignments, loading, error, reload };
}

export function useEligibility(slotId: number | null) {
  const [rows, setRows] = useState<Eligibility[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const reload = useCallback(() => {
    if (slotId === null) {
      setRows([]);
      return;
    }
    setLoading(true);
    setError(null);
    assignmentsApi
      .eligibility(slotId)
      .then(setRows)
      .catch((e: unknown) => setError(toMessage(e)))
      .finally(() => setLoading(false));
  }, [slotId]);

  useEffect(() => {
    reload();
  }, [reload]);

  return { rows, loading, error, reload };
}
