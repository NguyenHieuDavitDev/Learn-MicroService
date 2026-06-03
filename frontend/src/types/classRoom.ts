export interface ClassRoom {
  id: number;
  classCode: string;
  name: string;
  description?: string;
  department?: string;
  maxCapacity: number;
  studentCount: number;
  createdAt: string;
  updatedAt?: string;
}

export interface ClassStudent {
  studentId: number;
  studentCode: string;
  fullName: string;
  email: string;
  phone?: string;
  enrolledAt: string;
}

export interface ClassRoomDetail extends ClassRoom {
  students: ClassStudent[];
}

export interface CreateClassRequest {
  classCode: string;
  name: string;
  description?: string;
  department?: string;
  maxCapacity: number;
}

export type UpdateClassRequest = CreateClassRequest;
