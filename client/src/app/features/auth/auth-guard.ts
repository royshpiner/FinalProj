import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthApi } from './auth-api';

export const authGuard: CanActivateFn = () => {
  const auth = inject(AuthApi);
  const router = inject(Router);

  return auth.getAccessToken() ? true : router.createUrlTree(['/login']);
};