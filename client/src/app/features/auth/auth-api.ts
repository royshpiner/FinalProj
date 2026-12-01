import { HttpClient } from '@angular/common/http';
import { inject, Injectable,signal } from '@angular/core';
import { catchError, switchMap, tap ,throwError } from 'rxjs';


interface LoginCredentials {
  email: string;
  password: string;
}
interface LoginResponse {
  accessToken: string;
  expiresAt: string;
}
interface CurrentUser {
  readonly userId: string;
  readonly email: string | null;
  readonly roles: readonly string[];
}

@Injectable({ providedIn: 'root' })
export class AuthApi {
  private readonly http = inject(HttpClient);
  private session: LoginResponse | null = null;
  private readonly currentUserState = signal<CurrentUser | null>(null);
  readonly currentUser = this.currentUserState.asReadonly();

  signIn(credentials: LoginCredentials) {
    this.clearSession();

    return this.http.post<LoginResponse>('/api/auth/login', credentials, {
      timeout: 15_000,
    }).pipe(
      switchMap((session) => {
        this.session = session;
        return this.http.get<CurrentUser>('/api/auth/me', {
          timeout: 15_000,
        }).pipe(
          tap((user) => this.currentUserState.set(user)),
          catchError(() => {
            this.clearSession();
            return throwError(() => new Error('Could not verify the sign-in session.'));
          }),
        );
      }),
    );
  }
  clearSession(): void {
    this.session = null;
    this.currentUserState.set(null);
  }
  getAccessToken(): string | null {
    const session = this.session;

    return session && Date.parse(session.expiresAt) > Date.now()
      ? session.accessToken
      : null;
  }
}
