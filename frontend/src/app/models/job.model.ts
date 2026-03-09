export type AppPhase = 'idle' | 'uploading' | 'processing' | 'ready' | 'error';

export interface GenerateInput {
  type: 'url' | 'file';
  value: string | File;
}

export interface JobStatusResponse {
  status: string;
  error?: string;
}
