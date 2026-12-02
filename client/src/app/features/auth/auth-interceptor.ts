import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { tap } from 'rxjs';
import { AuthApi } from './auth-api';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  if (!request.url.startsWith('/api/') || request.headers.has('Authorization')) {
    return next(request);
  }

  const apiRequest = ['GET', 'HEAD', 'OPTIONS'].includes(request.method)
    ? request
    : request.clone({ setHeaders: { 'X-Dashop-Session': '1' } });

  if (request.url.startsWith('/api/auth/')) {
    return next(apiRequest);
  }

  const auth = inject(AuthApi);
  const router = inject(Router);
  const user = auth.currentUser();

  return next(apiRequest).pipe(
    tap({
      error: (error: unknown) => {
        if (
          error instanceof HttpErrorResponse &&
          error.status === 401 &&
          user &&
          auth.currentUser() === user
        ) {
          auth.clearSession();
          void router.navigateByUrl('/login', { replaceUrl: true });
        }
      },
    }),
  );
};
