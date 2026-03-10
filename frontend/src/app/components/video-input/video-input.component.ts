import { Component, output, input, ChangeDetectionStrategy } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { GenerateInput } from '../../models/job.model';

@Component({
  selector: 'app-video-input',
  standalone: true,
  imports: [FormsModule],
  templateUrl: './video-input.component.html',
  styleUrl: './video-input.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class VideoInputComponent {
  disabled = input(false);
  error = input<string | null>(null);
  generate = output<GenerateInput>();

  url = '';
  selectedFile: File | null = null;

  onFileSelected(event: Event) {
    const input = event.target as HTMLInputElement;
    this.selectedFile = input.files?.[0] ?? null;
  }

  onSubmit() {
    if (this.selectedFile) {
      this.generate.emit({ type: 'file', value: this.selectedFile });
    } else if (this.url.trim()) {
      this.generate.emit({ type: 'url', value: this.url.trim() });
    }
  }

  get canSubmit(): boolean {
    return !this.disabled() && (!!this.selectedFile || !!this.url.trim());
  }
}
