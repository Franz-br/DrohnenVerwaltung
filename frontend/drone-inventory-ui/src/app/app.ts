import { Component, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthApi } from './auth/auth-api';

@Component({
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  selector: 'app-root',
  styleUrl: './app.css',
  templateUrl: './app.html',
})
export class App {
  private readonly authApi = inject(AuthApi);
  private readonly router = inject(Router);

  protected readonly links = [
    { path: '/drones', label: 'Drones' },
    { path: '/student-groups', label: 'Student groups' },
    { path: '/loans/new', label: 'Loan a drone' },
    { path: '/loans', label: 'Active loans' },
    { path: '/loans/history', label: 'Loan history' }
  ];

  protected logOut(): void {
    this.authApi.logout().subscribe(() => void this.router.navigateByUrl('/login'));
  }
}
