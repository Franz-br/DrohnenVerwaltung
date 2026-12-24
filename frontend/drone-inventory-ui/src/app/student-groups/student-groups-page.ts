import { Component, ElementRef, inject, signal, viewChild } from '@angular/core';
import { StudentGroup } from '../api/api-models';
import { problemMessage } from '../api/problem-message';
import { StudentGroupApi } from './student-group-api';
import { StudentGroupForm } from './student-group-form';

// Lists all student groups and lets the teacher add new ones (REQ-003).
@Component({
  selector: 'app-student-groups-page',
  imports: [StudentGroupForm],
  templateUrl: './student-groups-page.html',
  styleUrl: './student-groups-page.css'
})
export class StudentGroupsPage {
  private readonly studentGroupApi = inject(StudentGroupApi);

  protected readonly groups = signal<StudentGroup[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);

  protected readonly editing = signal<StudentGroup | null>(null);
  // Result of the last deletion. Loading errors are shown separately.
  protected readonly deleteError = signal<string | null>(null);
  protected readonly confirmation = signal('');

  private readonly heading = viewChild.required<ElementRef<HTMLElement>>('heading');

  constructor() {
    this.load();
  }

  protected finishEditing(): void {
    this.editing.set(null);
    this.load();
  }

  // The backend decides whether a group can be deleted: one with loans has to stay (REQ-010).
  protected delete(group: StudentGroup): void {
    if (!window.confirm(`Delete the student group "${group.name}"? This cannot be undone.`)) {
      return;
    }
    this.confirmation.set('');
    this.studentGroupApi.delete(group.id).subscribe({
      next: () => {
        this.deleteError.set(null);
        this.confirmation.set(`${group.name} was deleted.`);
        if (this.editing()?.id === group.id) {
          this.editing.set(null);
        }
        // The pressed button disappears with its row, so the focus needs a new place.
        this.heading().nativeElement.focus();
        this.load();
      },
      error: (error) => this.deleteError.set(problemMessage(error))
    });
  }

  protected load(): void {
    this.loading.set(true);
    this.studentGroupApi.list().subscribe({
      next: (groups) => {
        this.groups.set(groups);
        this.error.set(null);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('The student groups could not be loaded.');
        this.loading.set(false);
      }
    });
  }
}
