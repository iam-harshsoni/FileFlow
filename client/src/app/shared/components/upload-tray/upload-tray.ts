import { Component, inject, signal } from '@angular/core';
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

    protected toggle(): void {
        this.collapsed.update(value => !value);
    }
}
