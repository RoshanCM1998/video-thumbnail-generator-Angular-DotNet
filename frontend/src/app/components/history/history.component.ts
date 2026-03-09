import { Component, signal, inject, OnInit } from '@angular/core';
import { RouterLink } from '@angular/router';
import { DatePipe } from '@angular/common';
import { ThumbnailService } from '../../services/thumbnail.service';
import { JobSummary } from '../../models/job.model';

@Component({
  selector: 'app-history',
  standalone: true,
  imports: [RouterLink, DatePipe],
  templateUrl: './history.component.html',
  styleUrl: './history.component.scss'
})
export class HistoryComponent implements OnInit {
  private thumbnailService = inject(ThumbnailService);

  jobs = signal<JobSummary[]>([]);
  loading = signal(true);

  ngOnInit() {
    this.thumbnailService.listJobs().subscribe({
      next: (jobs) => {
        this.jobs.set(jobs);
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
      }
    });
  }

  formatDuration(seconds: number): string {
    const m = Math.floor(seconds / 60);
    const s = Math.floor(seconds % 60);
    return `${m}:${s.toString().padStart(2, '0')}`;
  }

  getThumbnailUrl(jobId: string): string {
    return this.thumbnailService.getThumbnailUrl(jobId);
  }
}
