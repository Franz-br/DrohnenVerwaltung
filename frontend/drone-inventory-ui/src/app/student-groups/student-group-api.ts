import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable } from 'rxjs';
import { CreateStudentGroupRequest, StudentGroup, UpdateStudentGroupRequest } from '../api/api-models';

@Service()
export class StudentGroupApi {
  private readonly http = inject(HttpClient);

  list(): Observable<StudentGroup[]> {
    return this.http.get<StudentGroup[]>('/api/student-groups');
  }

  create(request: CreateStudentGroupRequest): Observable<StudentGroup> {
    return this.http.post<StudentGroup>('/api/student-groups', request);
  }

  update(id: number, request: UpdateStudentGroupRequest): Observable<StudentGroup> {
    return this.http.put<StudentGroup>(`/api/student-groups/${id}`, request);
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`/api/student-groups/${id}`);
  }
}
