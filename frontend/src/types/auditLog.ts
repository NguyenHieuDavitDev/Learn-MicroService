export interface AuditLog {
  id: number;
  eventType: string;
  studentId: number;
  studentCode: string;
  fullName: string;
  message: string;
  occurredAt: string;
  createdAt: string;
}
