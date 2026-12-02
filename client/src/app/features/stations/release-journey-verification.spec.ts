import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from '../../app.routes';
import { AuthApi } from '../auth/auth-api';

describe('Stations release journey verification', () => {
  it('releases a selected station and shows the same board message on the Released tab', async () => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter(routes),
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: AuthApi,
          useValue: {
            currentUser: signal({ email: 'admin@example.test', roles: ['Admin'] }),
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
    await harness.fixture.whenStable();

    page.querySelector<HTMLInputElement>('tbody input[type="checkbox"]')!.click();
    await harness.fixture.whenStable();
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
    await harness.fixture.whenStable();
    expect(page.querySelector('tbody')?.textContent).toContain('No blocked stations.');
    expect(page.querySelector('.message-entry')?.textContent).toContain('1 station temporarily released.');

    await router.navigateByUrl('/stations/released');
    TestBed.tick();
    http.expectOne({ method: 'GET', url: '/api/stations?status=released' }).flush([
      { ...station, releaseExpiresAt: expiresAt },
    ]);
    await harness.fixture.whenStable();
    expect(page.querySelector('tbody')?.textContent).toContain(station.ipAddress);
    expect(page.querySelector('.release-time')?.textContent?.trim()).toMatch(/^\d{2}:\d{2}:\d{2}$/);
    expect(page.querySelector('.message-entry')?.textContent).toContain('1 station temporarily released.');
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
