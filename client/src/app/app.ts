import { Component, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { UploadService } from './shared/documents/services/upload-service';
import { UploadTray } from './shared/components/upload-tray/upload-tray';

@Component({
  imports: [RouterOutlet, RouterLink, RouterLinkActive, UploadTray],
  selector: 'app-root',
  styleUrl: './app.css',
  templateUrl: './app.html',
})
export class App {
  protected readonly title = signal('client');

   constructor() {
        // Continue any upload that was interrupted by a crash or a closed tab.
        void inject(UploadService).resume();
    }
}
