import { Component, inject, signal } from '@angular/core';
import { form, FormField, required, submit } from '@angular/forms/signals';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { problemMessage } from '../api/problem-message';
import { AuthApi } from './auth-api';

// All teachers share one password, which is checked by the backend.
@Component({
  selector: 'app-login-page',
  imports: [FormField],
  templateUrl: './login-page.html',
  styleUrl: './login-page.css'
})
export class LoginPage {
  private readonly authApi = inject(AuthApi);
  private readonly router = inject(Router);

  private readonly model = signal({ password: '' });
  protected readonly loginForm = form(this.model, (path) => {
    required(path.password, { message: 'Please enter the password.' });
  });
  protected readonly serverError = signal<string | null>(null);

  protected logIn(event: Event): void {
    event.preventDefault();
    submit(this.loginForm, async () => {
      try {
        await firstValueFrom(this.authApi.login(this.model().password));
        await this.router.navigateByUrl('/drones');
      } catch (error) {
        this.serverError.set(problemMessage(error));
      }
      return undefined;
    });
  }
}
