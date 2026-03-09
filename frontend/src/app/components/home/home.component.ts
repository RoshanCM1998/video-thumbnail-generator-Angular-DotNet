import { Component, signal, inject } from '@angular/core';
import { Router } from '@angular/router';
import { ThumbnailService } from '../../services/thumbnail.service';
import { VideoInputComponent } from '../video-input/video-input.component';
import { GenerateInput } from '../../models/job.model';

@Component({
  selector: 'app-home',
  standalone: true,
  imports: [VideoInputComponent],
  templateUrl: './home.component.html',
  styleUrl: './home.component.scss'
})
export class HomeComponent {
  private thumbnailService = inject(ThumbnailService);
  private router = inject(Router);

  phase = signal<'idle' | 'uploading' | 'error'>('idle');
  errorMessage = signal<string | null>(null);

  onGenerate(input: GenerateInput) {
    this.phase.set('uploading');
    this.errorMessage.set(null);

    const request$ = input.type === 'url'
      ? this.thumbnailService.generateFromUrl(input.value as string)
      : this.thumbnailService.generateFromFile(input.value as File);

    request$.subscribe({
      next: (res) => {
        this.router.navigate(['/video', res.jobId]);
      },
      error: (err) => {
        this.errorMessage.set(err?.error?.error ?? 'Failed to submit video');
        this.phase.set('error');
      }
    });
  }
}
