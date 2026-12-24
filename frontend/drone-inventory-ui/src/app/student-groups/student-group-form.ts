import { Component, effect, ElementRef, inject, input, linkedSignal, output, signal, untracked, viewChild } from '@angular/core';
import { form, FormField, required, submit } from '@angular/forms/signals';
import { firstValueFrom } from 'rxjs';
import { StudentGroup } from '../api/api-models';
import { problemMessage } from '../api/problem-message';
import { StudentGroupApi } from './student-group-api';

// Creates a student group, or renames the given one (REQ-003). Name rules (not empty, unique) are enforced
// by the backend; the required check here only gives earlier feedback.
@Component({
  selector: 'app-student-group-form',
  imports: [FormField],
  templateUrl: './student-group-form.html',
  styleUrl: './student-group-form.css'
})
export class StudentGroupForm {
  private readonly studentGroupApi = inject(StudentGroupApi);

  // The group to rename. Without one the form creates a new group.
  readonly group = input<StudentGroup | null>(null);

  readonly created = output<StudentGroup>();
  readonly updated = output<StudentGroup>();
  readonly cancelled = output<void>();

  private readonly nameInput = viewChild.required<ElementRef<HTMLInputElement>>('nameInput');

  private readonly model = linkedSignal(() => ({ name: this.group()?.name ?? '' }));
  protected readonly groupForm = form(this.model, (path) => {
    required(path.name, { message: 'Please enter a name.' });
  });
  protected readonly serverError = signal<string | null>(null);

  constructor() {
    // Start clean whenever another group is edited, and take the user to the form.
    effect(() => {
      const group = this.group();
      untracked(() => {
        this.groupForm().reset();
        this.serverError.set(null);
        if (group) {
          this.nameInput().nativeElement.focus();
        }
      });
    });
  }

  protected save(event: Event): void {
    event.preventDefault();
    submit(this.groupForm, async () => {
      try {
        const edited = this.group();
        if (edited) {
          const group = await firstValueFrom(this.studentGroupApi.update(edited.id, this.model()));
          this.serverError.set(null);
          this.updated.emit(group);
          return undefined;
        }
        const group = await firstValueFrom(this.studentGroupApi.create(this.model()));
        this.serverError.set(null);
        this.groupForm().reset({ name: '' });
        this.created.emit(group);
      } catch (error) {
        this.serverError.set(problemMessage(error));
      }
      return undefined;
    });
  }
}
