export type AppPhase = 'idle' | 'uploading' | 'processing' | 'ready' | 'error';

export interface GenerateInput {
  type: 'url' | 'file';
  value: string | File;
}

export interface JobStatusResponse {
  status: string;
  error?: string;
}

export interface JobSummary {
  jobId: string;
  fileName: string | null;
  originalUrl: string | null;
  videoSource: string;
  duration: number;
  createdAt: string;
}
