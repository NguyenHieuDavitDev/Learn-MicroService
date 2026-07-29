export type UserRole = 'Admin' | 'Teacher' | 'Student';

/** Status TINYINT: 0 = Inactive, 1 = Active */
export type UserStatus = 0 | 1;

export interface UserPositionItem {
  id: string;
  code: string;
  name: string;
  isManagement: boolean;
}

export interface AuthUser {
  id: string;
  username: string;
  email: string;
  fullName: string;
  role: UserRole;
  roleId?: number;
  status: UserStatus;
  isLocked: boolean;
  failedLoginCount: number;
  lastLoginAt?: string | null;
  lastPasswordChangedAt?: string | null;
  createdAt: string;
  updatedAt?: string | null;
  /** Derived: status === 1 && !isLocked */
  isActive: boolean;
  studentId?: number | null;
  studentCode?: string | null;
  studentName?: string | null;
  positionIds?: string[];
  positions?: UserPositionItem[];
  permissionCodes?: string[];
}

export interface LoginRequest {
  username: string;
  password: string;
}

export interface LoginResponse {
  /** Access JWT — alias tương thích cũ */
  token: string;
  accessToken: string;
  refreshToken: string;
  tokenId: string;
  expiresAt: string;
  refreshExpiresAt: string;
  user: AuthUser;
}

export interface AuthSession {
  id: string;
  userId: string;
  createdAt: string;
  expiredAt: string;
  revokedAt?: string | null;
  isCurrent: boolean;
  isActive: boolean;
}

export interface CreateUserRequest {
  username: string;
  email: string;
  password: string;
  fullName: string;
  role: UserRole;
  studentId?: number | null;
  positionIds?: string[];
  autoAssignPositions?: boolean;
}

export interface UpdateUserRequest {
  email?: string;
  fullName?: string;
  role?: UserRole;
  status?: UserStatus;
  isLocked?: boolean;
  isActive?: boolean;
  newPassword?: string;
  studentId?: number | null;
  positionIds?: string[];
  autoAssignPositions?: boolean;
}

/** Role hệ thống → mã chức vụ mặc định (khớp backend RolePositionDefaults). */
export const ROLE_POSITION_DEFAULTS: Record<UserRole, string[]> = {
  Admin: ['DIRECTOR'],
  Teacher: ['LECTURER'],
  Student: ['LEARNER'],
};

export const ROLE_LABELS: Record<UserRole, string> = {
  Admin: 'Quản trị viên',
  Teacher: 'Giáo viên',
  Student: 'Học viên',
};

export const STATUS_LABELS: Record<UserStatus, string> = {
  0: 'Vô hiệu',
  1: 'Hoạt động',
};

export function canWrite(role: UserRole | null): boolean {
  return role === 'Admin' || role === 'Teacher';
}

export function canManageUsers(role: UserRole | null): boolean {
  return role === 'Admin';
}

export function canViewAuditLogs(role: UserRole | null): boolean {
  return role === 'Admin' || role === 'Teacher';
}

export function hasPermission(user: AuthUser | null | undefined, code: string): boolean {
  if (!user?.permissionCodes?.length) return user?.role === 'Admin';
  return user.permissionCodes.some(c => c.toLowerCase() === code.toLowerCase());
}
