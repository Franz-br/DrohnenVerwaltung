import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { Drone } from '../api/api-models';
import { DroneForm } from './drone-form';
import { DroneListPage } from './drone-list-page';

describe('DroneListPage', () => {
  let httpTesting: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [DroneListPage],
      providers: [provideHttpClient(), provideHttpClientTesting()]
    });
    httpTesting = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpTesting.verify());

  async function render(response: Drone[] | 'error') {
    const fixture = TestBed.createComponent(DroneListPage);
    const request = httpTesting.expectOne('/api/drones');
    expect(request.request.method).toBe('GET');
    if (response === 'error') {
      request.flush(null, { status: 500, statusText: 'Server Error' });
    } else {
      request.flush(response);
    }
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  it('lists drones with name, status and description', async () => {
    const page = await render([
      { id: 2, name: 'TELLO-02', description: 'reserve', status: 'Available' },
      {
        id: 7,
        name: 'TELLO-07',
        description: 'SSID: TELLO-9FA21B, rechter Propellerschutz beschädigt',
        status: 'Loaned'
      }
    ]);

    const rows = Array.from(page.querySelectorAll('tbody tr')).map((row) =>
      Array.from(row.querySelectorAll('td'))
        .slice(0, 3)
        .map((cell) => cell.textContent?.trim())
    );
    expect(rows).toEqual([
      ['TELLO-02', 'Available', 'reserve'],
      ['TELLO-07', 'Loaned', 'SSID: TELLO-9FA21B, rechter Propellerschutz beschädigt']
    ]);
  });

  it('shows a message when there are no drones', async () => {
    const page = await render([]);

    expect(page.textContent).toContain('No drones yet.');
    expect(page.querySelector('table')).toBeNull();
  });

  it('searches with the entered text and status', async () => {
    const fixture = TestBed.createComponent(DroneListPage);
    const page = fixture.nativeElement as HTMLElement;
    httpTesting.expectOne('/api/drones').flush([]);
    await fixture.whenStable();

    const search = page.querySelector<HTMLInputElement>('#drone-search')!;
    search.value = ' tello ';
    search.dispatchEvent(new Event('input'));
    const status = page.querySelector<HTMLSelectElement>('#drone-status')!;
    status.value = 'Loaned';
    status.dispatchEvent(new Event('input'));
    status.dispatchEvent(new Event('change'));
    page.querySelector<HTMLButtonElement>('.filter button')!.click();
    httpTesting.expectOne('/api/drones?search=tello&status=Loaned').flush([]);
    await fixture.whenStable();

    expect(page.textContent).toContain('No drones match your search.');
  });

  it('shows an error when the drones cannot be loaded', async () => {
    const page = await render('error');

    expect(page.querySelector('[role="alert"]')?.textContent).toContain('could not be loaded');
  });

  it('reloads the list after a drone was created', async () => {
    const fixture = TestBed.createComponent(DroneListPage);
    httpTesting.expectOne('/api/drones').flush([]);
    await fixture.whenStable();

    const tello07: Drone = { id: 7, name: 'TELLO-07', description: '', status: 'Available' };
    fixture.debugElement.query(By.directive(DroneForm)).componentInstance.created.emit(tello07);
    httpTesting.expectOne('/api/drones').flush([tello07]);
    await fixture.whenStable();

    expect((fixture.nativeElement as HTMLElement).querySelector('tbody td')?.textContent).toBe('TELLO-07');
  });

  describe('with a drone in the list', () => {
    const drone: Drone = { id: 7, name: 'TELLO-07', description: 'reserve', status: 'Available' };

    async function renderDrone() {
      const fixture = TestBed.createComponent(DroneListPage);
      document.body.appendChild(fixture.nativeElement);
      httpTesting.expectOne('/api/drones').flush([drone]);
      await fixture.whenStable();
      return { fixture, page: fixture.nativeElement as HTMLElement };
    }

    // The submit action runs asynchronously after the HTTP response, so give it a turn to finish.
    async function settle(fixture: { whenStable(): Promise<unknown> }) {
      await new Promise((resolve) => setTimeout(resolve));
      await fixture.whenStable();
    }

    afterEach(() => vi.restoreAllMocks());

    it('edits a drone and reloads the list', async () => {
      const { fixture, page } = await renderDrone();

      page.querySelector<HTMLButtonElement>('[aria-label="Edit TELLO-07"]')!.click();
      await fixture.whenStable();
      const name = page.querySelector<HTMLInputElement>('#drone-name')!;
      expect(name.value).toBe('TELLO-07');
      expect(document.activeElement).toBe(name);

      name.value = 'TELLO-08';
      name.dispatchEvent(new Event('input'));
      page.querySelector<HTMLButtonElement>('app-drone-form button[type="submit"]')!.click();
      await fixture.whenStable();
      const request = httpTesting.expectOne({ method: 'PUT', url: '/api/drones/7' });
      expect(request.request.body).toEqual({ name: 'TELLO-08', description: 'reserve' });
      request.flush({ ...drone, name: 'TELLO-08' });
      await settle(fixture);
      httpTesting.expectOne('/api/drones').flush([{ ...drone, name: 'TELLO-08' }]);
      await fixture.whenStable();

      expect(page.querySelector('tbody td')?.textContent).toBe('TELLO-08');
      expect(name.value).toBe('');
      expect(page.querySelector('app-drone-form h2')?.textContent).toBe('Add a drone');
    });

    it('discards the changes on cancel', async () => {
      const { fixture, page } = await renderDrone();

      page.querySelector<HTMLButtonElement>('[aria-label="Edit TELLO-07"]')!.click();
      await fixture.whenStable();
      page.querySelector<HTMLButtonElement>('app-drone-form .secondary')!.click();
      await fixture.whenStable();

      expect(page.querySelector<HTMLInputElement>('#drone-name')!.value).toBe('');
    });

    it('deletes a drone after a confirmation', async () => {
      vi.spyOn(window, 'confirm').mockReturnValue(true);
      const { fixture, page } = await renderDrone();

      page.querySelector<HTMLButtonElement>('[aria-label="Delete TELLO-07"]')!.click();
      httpTesting.expectOne({ method: 'DELETE', url: '/api/drones/7' }).flush(null);
      httpTesting.expectOne('/api/drones').flush([]);
      await fixture.whenStable();

      expect(page.querySelector('[role="status"]')?.textContent).toBe('TELLO-07 was deleted.');
      expect(document.activeElement).toBe(page.querySelector('h1'));
    });

    it('does not delete a drone without a confirmation', async () => {
      vi.spyOn(window, 'confirm').mockReturnValue(false);
      const { page } = await renderDrone();

      page.querySelector<HTMLButtonElement>('[aria-label="Delete TELLO-07"]')!.click();

      httpTesting.expectNone({ method: 'DELETE', url: '/api/drones/7' });
    });

    it('shows why a drone cannot be deleted', async () => {
      vi.spyOn(window, 'confirm').mockReturnValue(true);
      const { fixture, page } = await renderDrone();
      const detail = 'The drone "TELLO-07" cannot be deleted because it has loans.';

      page.querySelector<HTMLButtonElement>('[aria-label="Delete TELLO-07"]')!.click();
      httpTesting
        .expectOne({ method: 'DELETE', url: '/api/drones/7' })
        .flush({ status: 409, detail }, { status: 409, statusText: 'Conflict' });
      await fixture.whenStable();

      expect(page.querySelector('[role="alert"]')?.textContent).toBe(detail);
      expect(page.querySelector('tbody tr')).not.toBeNull();
    });
  });
});
