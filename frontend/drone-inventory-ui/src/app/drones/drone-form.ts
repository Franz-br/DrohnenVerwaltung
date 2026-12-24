import { Component, effect, ElementRef, inject, input, linkedSignal, output, signal, untracked, viewChild } from '@angular/core';
import { form, FormField, required, submit } from '@angular/forms/signals';
import { firstValueFrom } from 'rxjs';
import { Drone } from '../api/api-models';
import { problemMessage } from '../api/problem-message';
import { DroneApi } from './drone-api';

// Creates a drone, or edits the given one, with name and description (REQ-001). The status is never entered:
// it is derived by the backend. Name rules (not empty, unique) are enforced by the backend;
// the required check here only gives earlier feedback.
@Component({
  selector: 'app-drone-form',
  imports: [FormField],
  templateUrl: './drone-form.html',
  styleUrl: './drone-form.css'
})
export class DroneForm {
  private readonly droneApi = inject(DroneApi);

  // The drone to edit. Without one the form creates a new drone.
  readonly drone = input<Drone | null>(null);

  readonly created = output<Drone>();
  readonly updated = output<Drone>();
  readonly cancelled = output<void>();

  private readonly nameInput = viewChild.required<ElementRef<HTMLInputElement>>('nameInput');

  private readonly model = linkedSignal(() => ({
    name: this.drone()?.name ?? '',
    description: this.drone()?.description ?? ''
  }));
  protected readonly droneForm = form(this.model, (path) => {
    required(path.name, { message: 'Please enter a name.' });
  });
  protected readonly serverError = signal<string | null>(null);

  constructor() {
    // Start clean whenever another drone is edited, and take the user to the form.
    effect(() => {
      const drone = this.drone();
      untracked(() => {
        this.droneForm().reset();
        this.serverError.set(null);
        if (drone) {
          this.nameInput().nativeElement.focus();
        }
      });
    });
  }

  protected save(event: Event): void {
    event.preventDefault();
    submit(this.droneForm, async () => {
      try {
        const edited = this.drone();
        if (edited) {
          const drone = await firstValueFrom(this.droneApi.update(edited.id, this.model()));
          this.serverError.set(null);
          this.updated.emit(drone);
          return undefined;
        }
        const drone = await firstValueFrom(this.droneApi.create(this.model()));
        this.serverError.set(null);
        this.droneForm().reset({ name: '', description: '' });
        this.created.emit(drone);
      } catch (error) {
        this.serverError.set(problemMessage(error));
      }
      return undefined;
    });
  }
}
