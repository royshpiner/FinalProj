import { HttpClient } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { catchError, defer, Observable, of, switchMap, tap, throwError } from 'rxjs';

interface LoginCredentials {
  readonly email: string;
  readonly password: string;
}

interface CurrentUser {
  readonly userId: string;
  readonly email: string | null;
  readonly roles: readonly string[];
}

@Injectable({ providedIn: 'root' })
export class AuthApi {
  private readonly http = inject(HttpClient);
  private readonly user = signal<CurrentUser | null>(null);
  readonly currentUser = this.user.asReadonly();

  restoreSession(): Observable<CurrentUser | null> {
    return this.verifySession().pipe(catchError(() => of(null)));
  }

  signIn(credentials: LoginCredentials): Observable<CurrentUser> {
    return defer(() => {
      this.clearSession();

      return this.http
        .post<void>('/api/auth/login', credentials, {
          timeout: 15_000,
        })
        .pipe(
          switchMap(() =>
            this.verifySession().pipe(
              catchError(() =>
                throwError(() => new Error('Could not verify the sign-in session.')),
              ),
            ),
          ),
        );
    });
  }

  signOut(): Observable<void> {
    return this.http
      .post<void>('/api/auth/logout', null, { timeout: 15_000 })
      .pipe(tap(() => this.clearSession()));
  }

  clearSession(): void {
    this.user.set(null);
  }

  private verifySession(): Observable<CurrentUser> {
    return this.http
      .get<CurrentUser>('/api/auth/me', { timeout: 15_000 })
      .pipe(tap((user) => this.user.set(user)));
  }
}
