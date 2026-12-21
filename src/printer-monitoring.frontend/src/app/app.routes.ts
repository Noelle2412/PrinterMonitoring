import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    loadComponent: () => import('./dashboard').then((module) => module.Dashboard),
  },
  {
    path: 'printers/:printerId',
    loadComponent: () => import('./printer-detail').then((module) => module.PrinterDetail),
  },
  { path: '**', redirectTo: '' },
];
