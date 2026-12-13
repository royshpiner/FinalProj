import { inject } from '@angular/core';
import { Router, Routes } from '@angular/router';
import { authGuard } from './features/auth/auth-guard';
import { adminGuard } from './features/auth/admin-guard';
import { AuthApi } from './features/auth/auth-api';

export const routes: Routes = [
  { path: '', redirectTo: 'login', pathMatch: 'full' },
  {
    path: 'login',
    title: 'Log in | DASHOP',
    canActivate: [
      () =>
        inject(AuthApi).currentUser() ? inject(Router).createUrlTree(['/stations/blocked']) : true,
    ],
    loadComponent: () => import('./features/auth/login/login').then(({ Login }) => Login),
  },
  {
    path: '',
    loadComponent: () =>
      import('./layout/dashboard-shell/dashboard-shell').then(
        ({ DashboardShell }) => DashboardShell,
      ),
    canActivateChild: [authGuard],
    children: [
      {
        path: 'stations',
        children: [
          { path: '', redirectTo: 'blocked', pathMatch: 'full' },
          {
            path: 'blocked',
            title: 'Blocked Endpoints | DASHOP',
            loadComponent: () =>
              import('./features/stations/blocked/blocked').then(({ Blocked }) => Blocked),
          },
          {
            path: 'released',
            title: 'Temporarily Released Endpoints | DASHOP',
            loadComponent: () =>
              import('./features/stations/released/released').then(({ Released }) => Released),
          },
        ],
      },
      {
        path: 'admin',
        canActivateChild: [adminGuard],
        loadComponent: () =>
          import('./features/admin/admin-layout/admin-layout').then(
            ({ AdminLayout }) => AdminLayout,
          ),
        children: [
          {
            path: '',
            redirectTo: 'users',
            pathMatch: 'full',
          },
          {
            path: 'users',
            title: 'Users | DASHOP',
            loadComponent: () => import('./features/admin/users/users').then(({ Users }) => Users),
          },
          {
            path: 'notifications',
            title: 'Notifications | DASHOP',
            loadComponent: () =>
              import('./features/admin/notifications/notifications').then(
                ({ Notifications }) => Notifications,
              ),
          },
        ],
      },
    ],
  },
];
