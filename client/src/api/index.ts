import { http } from './client';
import type {
  Assignment,
  Coverage,
  Eligibility,
  LoginResponse,
  Member,
  MemberCreated,
  MemberListResponse,
  MemberRole,
  Role,
  Slot,
  UserInfo,
} from '../types';

// ---------- auth ----------
export const authApi = {
  login: (username: string, password: string) =>
    http.post<LoginResponse>('/auth/login', { username, password }).then((r) => r.data),
  me: () => http.get<UserInfo>('/auth/me').then((r) => r.data),
  guest: () => http.post<LoginResponse>('/auth/guest').then((r) => r.data),
  changePassword: (currentPassword: string, newPassword: string) =>
    http.post('/auth/change-password', { currentPassword, newPassword }),
};

// ---------- members ----------
export const membersApi = {
  list: (params: { search?: string; type?: string; page?: number; pageSize?: number }) =>
    http.get<MemberListResponse>('/members', { params }).then((r) => r.data),
  get: (id: number) => http.get<Member>(`/members/${id}`).then((r) => r.data),
  create: (body: { fullName: string; birthYear: number; memberType: string; password: string }) =>
    http.post<MemberCreated>('/members', body).then((r) => r.data),
  update: (id: number, body: { fullName: string; birthYear: number; memberType: string; isActive?: boolean; password?: string }) =>
    http.put<Member>(`/members/${id}`, body).then((r) => r.data),
  remove: (id: number) => http.delete(`/members/${id}`),
};

// ---------- roles ----------
export const rolesApi = {
  list: (search?: string) => http.get<Role[]>('/roles', { params: { search } }).then((r) => r.data),
  create: (body: Omit<Role, 'id'>) => http.post<Role>('/roles', body).then((r) => r.data),
  update: (id: number, body: Omit<Role, 'id'>) =>
    http.put<Role>(`/roles/${id}`, body).then((r) => r.data),
  remove: (id: number) => http.delete(`/roles/${id}`),
  members: (id: number) => http.get<MemberRole[]>(`/roles/${id}/members`).then((r) => r.data),
};

// ---------- member-roles ----------
export const memberRolesApi = {
  certify: (body: { memberId: number; roleId: number; certifiedOn: string }) =>
    http.post<MemberRole>('/member-roles', body).then((r) => r.data),
  revoke: (memberId: number, roleId: number) => http.delete(`/member-roles/${memberId}/${roleId}`),
};

// ---------- slots ----------
export const slotsApi = {
  list: (params: { date?: string; roleId?: number; onlyMissing?: boolean }) =>
    http.get<Slot[]>('/slots', { params }).then((r) => r.data),
  create: (body: { slotDate: string; startTime: string; endTime: string; roleId: number }) =>
    http.post<Slot>('/slots', body).then((r) => r.data),
  remove: (id: number) => http.delete(`/slots/${id}`),
  coverage: (date?: string) =>
    http.get<Coverage[]>('/slots/coverage', { params: { date } }).then((r) => r.data),
};

// ---------- assignments ----------
export const assignmentsApi = {
  list: (params: { slotId?: number; memberId?: number }) =>
    http.get<Assignment[]>('/assignments', { params }).then((r) => r.data),
  create: (body: { slotId: number; memberId: number }) =>
    http.post<Assignment>('/assignments', body).then((r) => r.data),
  remove: (id: number) => http.delete(`/assignments/${id}`),
  eligibility: (slotId: number) =>
    http.get<Eligibility[]>('/assignments/eligibility', { params: { slotId } }).then((r) => r.data),
  mine: () => http.get<Assignment[]>('/me/assignments').then((r) => r.data),
};
