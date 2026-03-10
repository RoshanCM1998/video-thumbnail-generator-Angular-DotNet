import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', loadComponent: () => import('./components/home/home.component').then(m => m.HomeComponent) },
  { path: 'video/:jobId', loadComponent: () => import('./components/video-page/video-page.component').then(m => m.VideoPageComponent) },
  { path: 'history', loadComponent: () => import('./components/history/history.component').then(m => m.HistoryComponent) },
];
