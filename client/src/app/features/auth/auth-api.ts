import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';

interface LoginCredentials {
  email: string;
  password: string;
}

@Injectable({ providedIn: 'root' })
export class AuthApi {
  private readonly http = inject(HttpClient);

  signIn(credentials: LoginCredentials) {
    return this.http.post<void>('/api/auth/login', credentials, {
      timeout: 15_000,
    });
  }
}