import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', redirectTo: 'login', pathMatch: 'full' },
  {
    path: 'login',
    title: 'Log in | DASHOP',
    loadComponent: () => import('./features/auth/login/login').then(({ Login }) => Login),
  },
];