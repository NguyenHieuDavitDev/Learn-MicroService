export interface Student {

  id: number;

  studentCode: string;

  fullName: string;

  email: string;

  phone?: string;

  dateOfBirth: string;

  address?: string;

  classRoomId?: number | null;

  classCode?: string;

  className?: string;

  createdAt: string;

  updatedAt?: string;

}



export interface CreateStudentRequest {

  /** Để trống — server tự sinh SV001, SV002, ... */
  studentCode?: string;

  fullName: string;

  email: string;

  phone?: string;

  dateOfBirth: string;

  address?: string;

  classRoomId?: number | null;

}



export type UpdateStudentRequest = CreateStudentRequest;



export interface PagedResult<T> {

  items: T[];

  page: number;

  pageSize: number;

  totalCount: number;

  totalPages: number;

}

