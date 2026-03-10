import { Component, input, output, OnInit, OnDestroy, inject, ChangeDetectionStrategy, signal } from '@angular/core';
import { Subscription, interval, switchMap, takeWhile } from 'rxjs';
import { ThumbnailService } from '../../services/thumbnail.service';

@Component({
  selector: 'app-status-indicator',
  standalone: true,
  templateUrl: './status-indicator.component.html',
  styleUrl: './status-indicator.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class StatusIndicatorComponent implements OnInit, OnDestroy {
  jobId = input.required<string>();
  done = output<void>();
  error = output<string>();

  private sub?: Subscription;
  private thumbnailService = inject(ThumbnailService);

  statusText = signal('Processing video...');

  ngOnInit() {
    this.sub = interval(2000).pipe(
      switchMap(() => this.thumbnailService.getStatus(this.jobId())),
      takeWhile(res => res.status !== 'done' && res.status !== 'error', true)
    ).subscribe({
      next: (res) => {
        if (res.status === 'processing') {
          this.statusText.set('Processing video... this may take a moment.');
        } else if (res.status === 'done') {
          this.done.emit();
        } else if (res.status === 'error') {
          this.error.emit(res.error ?? 'Processing failed');
        }
      },
      error: (err) => {
        this.error.emit('Failed to check status');
      }
    });
  }

  ngOnDestroy() {
    this.sub?.unsubscribe();
  }
}
