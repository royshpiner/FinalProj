import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { AuthApi } from './auth-api';
import { authInterceptor } from './auth-interceptor';

describe('Authentication session', () => {
  const credentials = { email: 'admin@example.test', password: 'test-password' };
  const user = { userId: 'test-id', email: credentials.email, roles: ['Admin'] };
  let auth: AuthApi;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        provideRouter([]),
      ],
    });
    auth = TestBed.inject(AuthApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  function respondToLogin() {
    const login = http.expectOne({ method: 'POST', url: '/api/auth/login' });
    expect(login.request.headers.has('Authorization')).toBe(false);
    expect(login.request.headers.get('X-Dashop-Session')).toBe('1');
    login.flush(null, { status: 204, statusText: 'No Content' });
    const verification = http.expectOne({ method: 'GET', url: '/api/auth/me' });
    expect(verification.request.headers.has('Authorization')).toBe(false);
    return verification;
  }

  it('makes the session available only after the API verifies the token', () => {
    auth.signIn(credentials).subscribe();
    const verification = respondToLogin();

    expect(auth.currentUser()).toBeNull();

    verification.flush(user);

    expect(auth.currentUser()).toEqual(user);
  });

  it('leaves no usable session if verification is cancelled', () => {
    const signIn = auth.signIn(credentials).subscribe();
    const verification = respondToLogin();

    signIn.unsubscribe();

    expect(verification.cancelled).toBe(true);
    expect(auth.currentUser()).toBeNull();
  });

  it('restores the verified user on startup and signs out through the API', () => {
    auth.restoreSession().subscribe();
    expect(auth.currentUser()).toBeNull();
    http.expectOne({ method: 'GET', url: '/api/auth/me' }).flush(user);
    expect(auth.currentUser()).toEqual(user);

    auth.signOut().subscribe();
    const logout = http.expectOne({ method: 'POST', url: '/api/auth/logout' });
    expect(logout.request.headers.get('X-Dashop-Session')).toBe('1');
    expect(auth.currentUser()).toEqual(user);
    logout.flush(null, { status: 204, statusText: 'No Content' });
    expect(auth.currentUser()).toBeNull();
  });

  it('clears the current session when a protected request receives a 401', () => {
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    auth.signIn(credentials).subscribe();
    respondToLogin().flush(user);
    TestBed.inject(HttpClient).get('/api/stations').subscribe({ error: vi.fn() });
    const stations = http.expectOne('/api/stations');
    expect(stations.request.headers.has('Authorization')).toBe(false);

    stations.flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(auth.currentUser()).toBeNull();
    expect(navigate).toHaveBeenCalledWith('/login', { replaceUrl: true });
  });

  it('keeps a newer session when an older request receives a late 401', () => {
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    auth.signIn(credentials).subscribe();
    respondToLogin().flush(user);
    TestBed.inject(HttpClient).get('/api/stations').subscribe({ error: vi.fn() });
    const oldRequest = http.expectOne('/api/stations');

    auth.signIn(credentials).subscribe();
    const newerUser = { ...user, userId: 'newer-id' };
    respondToLogin().flush(newerUser);
    oldRequest.flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(auth.currentUser()).toEqual(newerUser);
    expect(navigate).not.toHaveBeenCalled();
  });
});
