import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from '../../app.routes';
import { DashboardNotificationsConnection } from '../../layout/dashboard-shell/dashboard-notifications-connection';
import { DashboardShell } from '../../layout/dashboard-shell/dashboard-shell';
import { AuthApi } from '../auth/auth-api';

describe('Stations release journey verification', () => {
  beforeEach(() => {
    TestBed.overrideComponent(DashboardShell, {
      remove: { providers: [DashboardNotificationsConnection] },
      add: {
        providers: [
          {
            provide: DashboardNotificationsConnection,
            useValue: {
              toasts: signal([]),
              start: () => Promise.resolve(),
              stop: () => Promise.resolve(),
            },
          },
        ],
      },
    });
  });

  it.each(['Admin', 'Operator'])('%s can release a station across tabs', async (role) => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter(routes),
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: AuthApi,
          useValue: {
            currentUser: signal({ email: 'demo@example.test', roles: [role] }),
          },
        },
      ],
    });
    const station = {
      id: 'demo-station',
      macAddress: '02:00:00:00:00:10',
      ipAddress: '192.0.2.10',
      switchName: 'Demo Switch',
      switchPort: 'Gi1/0/8',
      operatingSystem: 'Ubuntu',
      blockType: 'Policy',
    };
    const router = TestBed.inject(Router);
    const http = TestBed.inject(HttpTestingController);
    const harness = await RouterTestingHarness.create();
    const page: HTMLElement = harness.fixture.nativeElement;
    await router.navigateByUrl('/stations/blocked');
    TestBed.tick();
    http.expectOne({ method: 'GET', url: '/api/stations' }).flush([station]);
    http.expectOne({ method: 'GET', url: '/api/activity' }).flush([]);
    await harness.fixture.whenStable();

    page.querySelector<HTMLInputElement>('tbody input[type="checkbox"]')!.click();
    await harness.fixture.whenStable();
    const switchOption = Array.from(page.querySelectorAll('app-station-column-picker label')).find(
      (label) => label.textContent?.trim() === 'Switch',
    );
    switchOption?.querySelector('input')?.click();
    await harness.fixture.whenStable();
    expect(page.querySelector('thead')?.textContent).not.toContain('Switch');
    expect(page.querySelector<HTMLInputElement>('tbody input[type="checkbox"]')?.checked).toBe(true);
    const blockedDetails = page.querySelector<HTMLButtonElement>('.station-expand')!;
    blockedDetails.click();
    await harness.fixture.whenStable();
    expect(blockedDetails.getAttribute('aria-expanded')).toBe('true');
    expect(page.querySelector('.station-detail-row')?.textContent).toContain(station.switchName);
    expect(page.querySelector<HTMLInputElement>('tbody input[type="checkbox"]')?.checked).toBe(true);
    const releaseButton = Array.from(page.querySelectorAll<HTMLButtonElement>('button')).find(
      (button) => button.textContent?.trim() === '1 hour',
    );
    expect(releaseButton).toBeDefined();
    releaseButton!.click();
    const release = http.expectOne({ method: 'POST', url: '/api/station-releases' });
    expect(release.request.body).toMatchObject({ stationIds: [station.id], durationHours: 1 });
    const now = Date.now();
    const expiresAt = new Date(now + 3_600_000).toISOString();
    release.flush([{
      stationId: station.id,
      releasedAt: new Date(now).toISOString(),
      expiresAt,
    }]);
    TestBed.tick();
    http.expectOne({ method: 'GET', url: '/api/stations' }).flush([]);
    http.expectOne({ method: 'GET', url: '/api/activity' }).flush([
      {
        id: `release:${release.request.body.requestId}`,
        createdAt: new Date(now).toISOString(),
        kind: 'station',
        severity: 'success',
        text: '1 station temporarily released.',
      },
    ]);
    await harness.fixture.whenStable();
    expect(page.querySelector('tbody')?.textContent).toContain('No blocked stations.');
    expect(page.querySelector<HTMLTableCellElement>('tbody td')?.colSpan).toBe(7);
    expect(page.querySelector('.station-detail-row')).toBeNull();
    expect(page.querySelector('.message-entry')?.textContent).toContain('1 station temporarily released.');

    await router.navigateByUrl('/stations/released');
    TestBed.tick();
    http.expectOne({ method: 'GET', url: '/api/stations?status=released' }).flush([
      { ...station, releaseExpiresAt: expiresAt },
    ]);
    await harness.fixture.whenStable();
    expect(page.querySelector('tbody')?.textContent).toContain(station.ipAddress);
    expect(page.querySelector('thead')?.textContent).not.toContain('Switch');
    expect(page.querySelector('tbody')?.textContent).not.toContain(station.switchName);
    expect(page.querySelector('.release-time')?.textContent?.trim()).toMatch(/^\d{2}:\d{2}:\d{2}$/);
    expect(page.querySelector('.message-entry')?.textContent).toContain('1 station temporarily released.');
    page.querySelector<HTMLButtonElement>('.station-expand')!.click();
    await harness.fixture.whenStable();
    expect(page.querySelector('.station-detail-row time')?.getAttribute('datetime')).toBe(expiresAt);
    const refreshButton = Array.from(
      page.querySelectorAll<HTMLButtonElement>('button'),
    ).find((button) => button.textContent?.trim() === 'Refresh');

    expect(refreshButton).toBeDefined();

    refreshButton!.click();

    TestBed.tick();

    http.expectOne({
      method: 'GET',
      url: '/api/stations?status=released',
    }).flush([]);

    await harness.fixture.whenStable();

    expect(page.querySelector('tbody')?.textContent)
      .toContain('No temporarily released stations.');
    expect(page.querySelector('.station-detail-row')).toBeNull();

    await router.navigateByUrl('/stations/blocked');

    TestBed.tick();

    http.expectOne({
      method: 'GET',
      url: '/api/stations',
    }).flush([station]);

    await harness.fixture.whenStable();

    expect(page.querySelector('tbody')?.textContent)
      .toContain(station.ipAddress);
    http.verify();
  });
});
