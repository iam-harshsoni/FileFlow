import { Component, effect, inject, signal } from '@angular/core';
import { UploadService } from '../../documents/services/upload-service';

@Component({
  imports: [],
  selector: 'app-upload-tray',
  styleUrl: './upload-tray.css',
  templateUrl: './upload-tray.html',
})
export class UploadTray {
    protected readonly uploads = inject(UploadService);
    protected readonly collapsed = signal(false);

    constructor() {
        // When the tray is gone, the next batch of uploads starts with it open.
        effect(() => {
            if (this.uploads.items().length === 0) this.collapsed.set(false);
        });
    }
    
    protected toggle(): void {
        this.collapsed.update(value => !value);
    }

    protected close(): void {
        this.uploads.clearFinished();
    }
}
