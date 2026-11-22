import { Component, inject } from '@angular/core';
import { NotificationService } from '../../services/notification.service';
import { BatchSummary } from '../../models/batch-summary.mode';

@Component({
  imports: [],
  selector: 'app-notification-toasts',
  styleUrl: './notification-toasts.css',
  templateUrl: './notification-toasts.html',
})
export class NotificationToasts {
    protected readonly notifications = inject(NotificationService);

    protected hasProblems(summary: BatchSummary): boolean {
        return summary.infectedFiles.length + summary.failedFiles.length > 0;
    }
}
