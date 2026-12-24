import { Component, ElementRef, inject, signal, viewChild } from '@angular/core';
import { form, FormField } from '@angular/forms/signals';
import { Drone, DroneStatus } from '../api/api-models';
import { problemMessage } from '../api/problem-message';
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

  protected readonly editing = signal<Drone | null>(null);
  // Result of the last deletion. Loading errors are shown separately.
  protected readonly deleteError = signal<string | null>(null);
  protected readonly confirmation = signal('');

  private readonly heading = viewChild.required<ElementRef<HTMLElement>>('heading');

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

  protected finishEditing(): void {
    this.editing.set(null);
    this.load();
  }

  // The backend decides whether a drone can be deleted: one with loans has to stay (REQ-010).
  protected delete(drone: Drone): void {
    if (!window.confirm(`Delete the drone "${drone.name}"? This cannot be undone.`)) {
      return;
    }
    this.confirmation.set('');
    this.droneApi.delete(drone.id).subscribe({
      next: () => {
        this.deleteError.set(null);
        this.confirmation.set(`${drone.name} was deleted.`);
        if (this.editing()?.id === drone.id) {
          this.editing.set(null);
        }
        // The pressed button disappears with its row, so the focus needs a new place.
        this.heading().nativeElement.focus();
        this.load();
      },
      error: (error) => this.deleteError.set(problemMessage(error))
    });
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
