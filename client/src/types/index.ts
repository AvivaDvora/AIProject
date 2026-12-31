export type MemberType = 'parent' | 'child';

export interface UserInfo {
  memberId: number;
  fullName: string;
  memberType: MemberType;
}

export interface LoginResponse {
  token: string;
  expiresAt: string;
  user: UserInfo;
}

export interface Member {
  id: number;
  fullName: string;
  birthYear: number;
  memberType: MemberType;
  isActive: boolean;
}

export interface MemberListResponse {
  items: Member[];
  total: number;
  page: number;
  pageSize: number;
}

export interface MemberCreated extends Member {
  temporaryPassword: string;
}

export interface Role {
  id: number;
  name: string;
  minAge: number;
  maxAge: number | null;
  minPeopleRequired: number;
  requiresCertification: boolean;
  certificationValidMonths: number | null;
}

export interface MemberRole {
  memberId: number;
  memberName: string;
  roleId: number;
  roleName: string;
  certifiedOn: string;
  expiresOn: string;
  status: 'valid' | 'expiring_soon' | 'expired';
}

export interface AssignedMember {
  assignmentId: number;
  memberId: number;
  memberName: string;
}

export interface Slot {
  id: number;
  slotDate: string;
  startTime: string;
  endTime: string;
  roleId: number;
  roleName: string;
  minPeopleRequired: number;
  assignedCount: number;
  assignedMembers: AssignedMember[];
}

export interface Coverage {
  slotId: number;
  roleName: string;
  startTime: string;
  endTime: string;
  required: number;
  assigned: number;
  missing: number;
  coveragePercent: number;
}

export interface Assignment {
  id: number;
  slotId: number;
  slotDate: string;
  startTime: string;
  endTime: string;
  roleId: number;
  roleName: string;
  memberId: number;
  memberName: string;
  assignedBy: number;
  createdAt: string;
}

export interface Eligibility {
  memberId: number;
  memberName: string;
  eligible: boolean;
  reasonCode: string | null;
  reason: string | null;
}

export interface ApiErrorBody {
  code: string;
  message: string;
  details?: Record<string, unknown> | null;
}
