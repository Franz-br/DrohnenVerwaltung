import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable } from 'rxjs';

// The backend keeps the login in an HttpOnly cookie, so there is no token to handle here.
@Service()
export class AuthApi {
  private readonly http = inject(HttpClient);

  login(password: string): Observable<void> {
    return this.http.post<void>('/api/auth/login', { password });
  }

  logout(): Observable<void> {
    return this.http.post<void>('/api/auth/logout', null);
  }
}
