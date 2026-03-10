import { Component, CUSTOM_ELEMENTS_SCHEMA, input, inject, AfterViewInit, ElementRef, ChangeDetectionStrategy } from '@angular/core';
import { ThumbnailService } from '../../services/thumbnail.service';
import 'vidstack/player';
import 'vidstack/player/ui';
import 'vidstack/player/layouts/default';
import 'media-icons/element';

@Component({
  selector: 'app-thumbnail-player',
  standalone: true,
  schemas: [CUSTOM_ELEMENTS_SCHEMA],
  templateUrl: './thumbnail-player.component.html',
  styleUrl: './thumbnail-player.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class ThumbnailPlayerComponent implements AfterViewInit {
  jobId = input.required<string>();
  private thumbnailService = inject(ThumbnailService);
  private el = inject(ElementRef);

  get videoUrl(): string {
    return this.thumbnailService.getVideoUrl(this.jobId());
  }

  get vttUrl(): string {
    return this.thumbnailService.getVttUrl(this.jobId());
  }

  ngAfterViewInit() {
    // Vidstack auto-detects color-scheme but can misapply "light" class.
    // Use a MutationObserver to force "dark" whenever Vidstack sets the class.
    const layout = this.el.nativeElement.querySelector('media-video-layout');
    if (layout) {
      const forceDark = () => {
        if (layout.classList.contains('light')) {
          layout.classList.remove('light');
          layout.classList.add('dark');
        }
      };
      forceDark();
      const observer = new MutationObserver(forceDark);
      observer.observe(layout, { attributes: true, attributeFilter: ['class'] });
    }
  }
}
