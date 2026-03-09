import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { JobStatusResponse, JobSummary } from '../models/job.model';

@Injectable({ providedIn: 'root' })
export class ThumbnailService {
  private http = inject(HttpClient);

  generateFromUrl(url: string): Observable<{ jobId: string }> {
    const formData = new FormData();
    formData.append('url', url);
    return this.http.post<{ jobId: string }>('/api/generate', formData);
  }

  generateFromFile(file: File): Observable<{ jobId: string }> {
    const formData = new FormData();
    formData.append('video', file);
    return this.http.post<{ jobId: string }>('/api/generate', formData);
  }

  getStatus(jobId: string): Observable<JobStatusResponse> {
    return this.http.get<JobStatusResponse>(`/api/status/${jobId}`);
  }

  getVideoUrl(jobId: string): string {
    return `/api/video/${jobId}`;
  }

  getVttUrl(jobId: string): string {
    return `/api/vtt/${jobId}`;
  }

  getThumbnailUrl(jobId: string): string {
    return `/api/thumbnails/${jobId}`;
  }

  listJobs(): Observable<JobSummary[]> {
    return this.http.get<JobSummary[]>('/api/jobs');
  }
}
