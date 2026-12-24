import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable } from 'rxjs';
import { CreateDroneRequest, Drone, DroneFilter, UpdateDroneRequest } from '../api/api-models';

@Service()
export class DroneApi {
  private readonly http = inject(HttpClient);

  // Empty filters are left out of the request.
  list(filter: DroneFilter = {}): Observable<Drone[]> {
    const params: Record<string, string> = {};
    if (filter.search) {
      params['search'] = filter.search;
    }
    if (filter.status) {
      params['status'] = filter.status;
    }
    return this.http.get<Drone[]>('/api/drones', { params });
  }

  create(request: CreateDroneRequest): Observable<Drone> {
    return this.http.post<Drone>('/api/drones', request);
  }

  update(id: number, request: UpdateDroneRequest): Observable<Drone> {
    return this.http.put<Drone>(`/api/drones/${id}`, request);
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`/api/drones/${id}`);
  }
}
