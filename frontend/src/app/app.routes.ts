import { Routes } from '@angular/router';
import { HomeComponent } from './components/home/home.component';
import { VideoPageComponent } from './components/video-page/video-page.component';
import { HistoryComponent } from './components/history/history.component';

export const routes: Routes = [
  { path: '', component: HomeComponent },
  { path: 'video/:jobId', component: VideoPageComponent },
  { path: 'history', component: HistoryComponent },
];
