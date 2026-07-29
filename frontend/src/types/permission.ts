/** Chuẩn RESOURCE.ACTION — VIEW / CREATE / UPDATE / DELETE */

export const PERMISSION_ACTIONS = ['VIEW', 'CREATE', 'UPDATE', 'DELETE'] as const;
export type PermissionAction = (typeof PERMISSION_ACTIONS)[number];

export const ACTION_LABELS: Record<PermissionAction, string> = {
  VIEW: 'Xem',
  CREATE: 'Thêm',
  UPDATE: 'Sửa',
  DELETE: 'Xóa',
};

export const PERMISSION_RESOURCES = [
  'STUDENT',
  'CLASS',
  'USER',
  'ROLE',
  'PERMISSION',
  'POSITION',
  'DEPARTMENT',
  'TYPE',
  'CONTRACT',
  'INSURANCE',
  'CERTIFICATE',
  'EXPERIENCE',
  'RESEARCH',
  'PROFILE',
  'AUDIT',
  'SESSION',
] as const;

export type PermissionResource = (typeof PERMISSION_RESOURCES)[number];

export const RESOURCE_LABELS: Record<PermissionResource, string> = {
  STUDENT: 'Học viên',
  CLASS: 'Lớp học',
  USER: 'Tài khoản',
  ROLE: 'Vai trò',
  PERMISSION: 'Permission',
  POSITION: 'Chức vụ',
  DEPARTMENT: 'Phòng ban',
  TYPE: 'Loại dữ liệu',
  CONTRACT: 'Hợp đồng',
  INSURANCE: 'Bảo hiểm',
  CERTIFICATE: 'Chứng chỉ',
  EXPERIENCE: 'Kinh nghiệm',
  RESEARCH: 'Công trình nghiên cứu',
  PROFILE: 'Hồ sơ nhân sự',
  AUDIT: 'Nhật ký sự kiện',
  SESSION: 'Phiên đăng nhập',
};

export function permissionCode(resource: string, action: string): string {
  return `${resource}.${action}`.toUpperCase();
}

export function parsePermissionCode(code: string): { resource: string; action: string } | null {
  const parts = code.trim().toUpperCase().split('.');
  if (parts.length < 2) return null;
  const action = parts[parts.length - 1];
  const resource = parts.slice(0, -1).join('.');
  return { resource, action };
}

export function isKnownAction(action: string): action is PermissionAction {
  return (PERMISSION_ACTIONS as readonly string[]).includes(action);
}
