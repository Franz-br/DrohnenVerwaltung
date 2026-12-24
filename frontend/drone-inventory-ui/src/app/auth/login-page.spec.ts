import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from '../app.routes';
import { authInterceptor } from './auth-interceptor';

describe('Login', () => {
  let httpTesting: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter(routes),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting()
      ]
    });
    httpTesting = TestBed.inject(HttpTestingController);
  });

  // Submitting and navigating run asynchronously after the HTTP response.
  async function settle(harness: RouterTestingHarness) {
    await new Promise((resolve) => setTimeout(resolve, 20));
    await harness.fixture.whenStable();
  }

  async function submitPassword(harness: RouterTestingHarness, value: string) {
    const page = harness.routeNativeElement!;
    const input = page.querySelector<HTMLInputElement>('#password')!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
    page.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    await harness.fixture.whenStable();
  }

  it('opens the drones page after the login', async () => {
    const harness = await RouterTestingHarness.create('/login');

    await submitPassword(harness, 'test');
    const request = httpTesting.expectOne({ method: 'POST', url: '/api/auth/login' });
    expect(request.request.body).toEqual({ password: 'test' });
    request.flush(null, { status: 204, statusText: 'No Content' });
    await settle(harness);

    expect(TestBed.inject(Router).url).toBe('/drones');
  });

  it('shows the backend message for a wrong password', async () => {
    const harness = await RouterTestingHarness.create('/login');

    await submitPassword(harness, 'wrong');
    httpTesting
      .expectOne('/api/auth/login')
      .flush({ detail: 'The password is wrong.' }, { status: 401, statusText: 'Unauthorized' });
    await settle(harness);

    expect(harness.routeNativeElement?.querySelector('[role="alert"]')?.textContent).toBe('The password is wrong.');
    expect(TestBed.inject(Router).url).toBe('/login');
  });

  it('shows the login page when the backend asks for a login', async () => {
    const harness = await RouterTestingHarness.create('/drones');

    httpTesting.expectOne('/api/drones').flush(null, { status: 401, statusText: 'Unauthorized' });
    await settle(harness);

    expect(TestBed.inject(Router).url).toBe('/login');
  });
});
