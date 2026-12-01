import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { catchError, switchMap, throwError } from 'rxjs';

interface LoginCredentials {
  email: string;
  password: string;
}
interface LoginResponse {
  accessToken: string;
  expiresAt: string;
}interface CurrentUser {
  userId: string;
  roles: string[];
}

@Injectable({ providedIn: 'root' })
export class AuthApi {
  private readonly http = inject(HttpClient);
  private session: LoginResponse | null = null;

  signIn(credentials: LoginCredentials) {
    this.session = null;

    return this.http.post<LoginResponse>('/api/auth/login', credentials, {
      timeout: 15_000,
    }).pipe(
      switchMap((session) => {
        this.session = session;

        return this.http.get<CurrentUser>('/api/auth/me', {
          timeout: 15_000,
        }).pipe(
          catchError(() => {
            this.session = null;
            return throwError(() => new Error('Could not verify the sign-in session.'));
          }),
        );
      }),
    );
  }

  getAccessToken(): string | null {
    const session = this.session;

    return session && Date.parse(session.expiresAt) > Date.now()
      ? session.accessToken
      : null;
  }
}