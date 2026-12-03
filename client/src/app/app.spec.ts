import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ApplicationInitStatus } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { appConfig } from './app.config';
import { routes } from './app.routes';

describe('App routing', () => {
  it('opens the login page from the root URL', async () => {
    TestBed.configureTestingModule({ providers: [provideRouter(routes)] });

    const harness = await RouterTestingHarness.create('/');

    expect(harness.routeNativeElement?.querySelector('h1')?.textContent)
      .toBe('Welcome back');
  });

  it('opens the requested Admin page after restoring the session on startup', async () => {
    TestBed.configureTestingModule({
      providers: [...appConfig.providers, provideHttpClientTesting()],
    });
    const http = TestBed.inject(HttpTestingController);
    http.expectOne({ method: 'GET', url: '/api/auth/me' }).flush({
      userId: 'test-id',
      email: 'admin@example.test',
      roles: ['Admin'],
    });
    await TestBed.inject(ApplicationInitStatus).donePromise;

    const harness = await RouterTestingHarness.create('/admin/users');

    expect(harness.routeNativeElement?.querySelector('h1')?.textContent?.trim()).toBe(
      'Admin settings',
    );
    http.expectOne({ method: 'GET', url: '/api/users' }).flush([]);
    http.expectOne({ method: 'GET', url: '/api/activity' }).flush([
      {
        id: 'user:previous-event',
        createdAt: '2026-01-01T08:00:00Z',
        kind: 'user',
        severity: 'success',
        text: 'Added user demo.',
      },
    ]);
    await harness.fixture.whenStable();
    expect(harness.routeNativeElement?.querySelector('.message-entry')?.textContent).toContain(
      'Added user demo.',
    );
    http.verify();
  });
});
