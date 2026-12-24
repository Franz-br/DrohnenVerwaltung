import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { Loan } from '../api/api-models';
import { LoanApi } from './loan-api';

const pageSize = 20;

// Lists the returned loans, which are kept permanently, with loan and return date (REQ-010),
// one page at a time.
@Component({
  selector: 'app-loan-history-page',
  imports: [DatePipe],
  templateUrl: './loan-history-page.html',
  styleUrl: './loan-table.css'
})
export class LoanHistoryPage {
  private readonly loanApi = inject(LoanApi);

  protected readonly loans = signal<Loan[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);

  protected readonly page = signal(1);
  private readonly total = signal(0);
  protected readonly pageCount = computed(() => Math.max(1, Math.ceil(this.total() / pageSize)));

  constructor() {
    this.load(1);
  }

  // The current page stays visible while the next one is loading.
  protected load(page: number): void {
    this.loading.set(true);
    this.loanApi.history(page, pageSize).subscribe({
      next: ({ loans, total }) => {
        this.loans.set(loans);
        this.total.set(total);
        this.page.set(page);
        this.error.set(null);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('The loan history could not be loaded.');
        this.loading.set(false);
      }
    });
  }
}
