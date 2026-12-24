import { Component, inject, signal } from '@angular/core';
import { form, FormField } from '@angular/forms/signals';
import { Drone, DroneStatus } from '../api/api-models';
import { DroneApi } from './drone-api';
import { DroneForm } from './drone-form';

// Lists all drones with name, status and description (REQ-002).
// The status comes from the backend, where it is derived from the active loan.
@Component({
  selector: 'app-drone-list-page',
  imports: [DroneForm, FormField],
  templateUrl: './drone-list-page.html',
  styleUrl: './drone-list-page.css'
})
export class DroneListPage {
  private readonly droneApi = inject(DroneApi);

  protected readonly drones = signal<Drone[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);

  private readonly filter = signal<{ search: string; status: DroneStatus | '' }>({
    search: '',
    status: ''
  });
  protected readonly filterForm = form(this.filter);
  // The filter of the shown list, which can differ from what is being typed.
  protected readonly filtered = signal(false);

  constructor() {
    this.load();
  }

  protected search(event: Event): void {
    event.preventDefault();
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    const filter = this.filter();
    this.droneApi.list({ search: filter.search.trim(), status: filter.status }).subscribe({
      next: (drones) => {
        this.drones.set(drones);
        this.filtered.set(filter.search.trim() !== '' || filter.status !== '');
        this.error.set(null);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('The drones could not be loaded.');
        this.loading.set(false);
      }
    });
  }
}
