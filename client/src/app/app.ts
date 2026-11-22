import { Component, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { UploadService } from './shared/documents/services/upload-service';
import { UploadTray } from './shared/components/upload-tray/upload-tray';
import { NotificationService } from './shared/notifications/services/notification.service';
import { NotificationToasts } from './shared/notifications/components/notification-toasts/notification-toasts';

@Component({
  imports: [RouterOutlet, RouterLink, RouterLinkActive, UploadTray, NotificationToasts],
  selector: 'app-root',
  styleUrl: './app.css',
  templateUrl: './app.html',
})
export class App {
  protected readonly title = signal('client');

   constructor() {
        // Continue any upload that was interrupted by a crash or a closed tab.
        void inject(UploadService).resume();

         // Listen for the final result of each job.
        void inject(NotificationService).start();
    }
}
