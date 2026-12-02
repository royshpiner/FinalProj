import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthApi } from './auth-api';

export const adminGuard: CanActivateFn = () => {
  const user = inject(AuthApi).currentUser();
  const router = inject(Router);

  if (!user) {
    return router.createUrlTree(['/login']);
  }

  return user.roles.includes('Admin')
    ? true
    : router.createUrlTree(['/stations/blocked']);
};
