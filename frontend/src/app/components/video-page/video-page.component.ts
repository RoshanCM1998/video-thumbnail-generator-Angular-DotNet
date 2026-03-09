import { Component, signal, inject, OnInit } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ThumbnailService } from '../../services/thumbnail.service';
import { ThumbnailPlayerComponent } from '../thumbnail-player/thumbnail-player.component';
import { StatusIndicatorComponent } from '../status-indicator/status-indicator.component';

@Component({
  selector: 'app-video-page',
  standalone: true,
  imports: [ThumbnailPlayerComponent, StatusIndicatorComponent, RouterLink],
  templateUrl: './video-page.component.html',
  styleUrl: './video-page.component.scss'
})
export class VideoPageComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private thumbnailService = inject(ThumbnailService);

  jobId = signal('');
  phase = signal<'loading' | 'processing' | 'ready' | 'error'>('loading');
  errorMessage = signal<string | null>(null);

  ngOnInit() {
    this.jobId.set(this.route.snapshot.paramMap.get('jobId')!);

    this.thumbnailService.getStatus(this.jobId()).subscribe({
      next: (res) => {
        if (res.status === 'done') {
          this.phase.set('ready');
        } else if (res.status === 'error') {
          this.phase.set('error');
          this.errorMessage.set(res.error ?? 'Processing failed');
        } else {
          this.phase.set('processing');
        }
      },
      error: () => {
        this.phase.set('error');
        this.errorMessage.set('Job not found');
      }
    });
  }

  onProcessingDone() {
    this.phase.set('ready');
  }

  onProcessingError(message: string) {
    this.phase.set('error');
    this.errorMessage.set(message);
  }
}
