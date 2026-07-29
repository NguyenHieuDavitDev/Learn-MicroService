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

  /** Để trống — server tự sinh HV001, HV002, ... */
  studentCode?: string;

  fullName: string;

  email: string;

  phone?: string;

  dateOfBirth: string;

  address?: string;

  classRoomId?: number | null;

}



export type UpdateStudentRequest = CreateStudentRequest;

export type { PagedResult } from './paging';

