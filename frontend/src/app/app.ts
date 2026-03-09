import { Component, signal } from '@angular/core';
import { ThumbnailService } from './services/thumbnail.service';
import { VideoInputComponent } from './components/video-input/video-input.component';
import { StatusIndicatorComponent } from './components/status-indicator/status-indicator.component';
import { ThumbnailPlayerComponent } from './components/thumbnail-player/thumbnail-player.component';
import { AppPhase, GenerateInput } from './models/job.model';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [VideoInputComponent, StatusIndicatorComponent, ThumbnailPlayerComponent],
  templateUrl: './app.html',
  styleUrl: './app.scss'
})
export class App {
  phase = signal<AppPhase>('idle');
  jobId = signal('');
  errorMessage = signal<string | null>(null);

  constructor(private thumbnailService: ThumbnailService) {}

  onGenerate(input: GenerateInput) {
    this.phase.set('uploading');
    this.errorMessage.set(null);

    const request$ = input.type === 'url'
      ? this.thumbnailService.generateFromUrl(input.value as string)
      : this.thumbnailService.generateFromFile(input.value as File);

    request$.subscribe({
      next: (res) => {
        this.jobId.set(res.jobId);
        this.phase.set('processing');
      },
      error: (err) => {
        this.errorMessage.set(err?.error?.error ?? 'Failed to submit video');
        this.phase.set('error');
      }
    });
  }

  onProcessingDone() {
    this.phase.set('ready');
  }

  onProcessingError(message: string) {
    this.errorMessage.set(message);
    this.phase.set('error');
  }

  reset() {
    this.phase.set('idle');
    this.jobId.set('');
    this.errorMessage.set(null);
  }
}
