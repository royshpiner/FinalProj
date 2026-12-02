import { inject } from '@angular/core';
import { CanActivateChildFn, Router } from '@angular/router';
import { AuthApi } from './auth-api';

export const authGuard: CanActivateChildFn = () => {
  const auth = inject(AuthApi);
  const router = inject(Router);

  return auth.currentUser() ? true : router.createUrlTree(['/login']);
};
