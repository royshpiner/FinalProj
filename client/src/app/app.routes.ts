import { Routes } from '@angular/router';
import { authGuard } from './features/auth/auth-guard';

export const routes: Routes = [
  { path: '', redirectTo: 'login', pathMatch: 'full' },
  {
    path: 'login',
    title: 'Log in | DASHOP',
    loadComponent: () => import('./features/auth/login/login').then(({ Login }) => Login),
  },
  {
    path: '',
    loadComponent: () =>
      import('./layout/dashboard-shell/dashboard-shell')
        .then(({ DashboardShell }) => DashboardShell),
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
    ],
  },
];
