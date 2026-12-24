import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { map, Observable } from 'rxjs';
import { CreateLoanRequest, Loan, LoanPage, LoanStatus } from '../api/api-models';

@Service()
export class LoanApi {
  private readonly http = inject(HttpClient);

  list(status: LoanStatus): Observable<Loan[]> {
    return this.http.get<Loan[]>('/api/loans', { params: { status } });
  }

  // The number of all returned loans is sent in a header next to the requested page.
  history(page: number, pageSize: number): Observable<LoanPage> {
    return this.http
      .get<Loan[]>('/api/loans', {
        params: { status: 'Returned', page, pageSize },
        observe: 'response'
      })
      .pipe(
        map((response) => ({
          loans: response.body ?? [],
          total: Number(response.headers.get('X-Total-Count') ?? 0)
        }))
      );
  }

  create(request: CreateLoanRequest): Observable<Loan> {
    return this.http.post<Loan>('/api/loans', request);
  }

  // The backend sets the return date, so the request has no body (REQ-009).
  returnLoan(id: number): Observable<Loan> {
    return this.http.post<Loan>(`/api/loans/${id}/return`, null);
  }
}
