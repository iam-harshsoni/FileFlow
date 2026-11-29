import { Injectable, Service, signal }              from '@angular/core';
import { BatchSummary }                             from '../models/batch-summary.mode';
import { HubConnectionBuilder, HubConnectionState } from '@microsoft/signalr';
import { environment }                              from '../../../../environments/environment.development';

export interface Toast {
    id     : number;
    summary: BatchSummary;
}

const RETRY_MS      = 5000;
const AUTO_CLOSE_MS = 10000;

@Injectable({
    providedIn: 'root'
})

export class NotificationService {
    readonly toasts = signal<Toast[]>([]);
    readonly batchCompleted = signal<BatchSummary | null>(null);

    private nextId = 1;

    private readonly connection = new HubConnectionBuilder()
        .withUrl(environment.hubUrl)
        .withAutomaticReconnect()
        .build();

      // Call once when the app starts.
    async start(): Promise<void> {
        this.connection.on('batchCompleted', (summary: BatchSummary) => {
            this.batchCompleted.set(summary);
            this.show(summary);
        });

          // Automatic reconnect gave up. Keep trying.
        this.connection.onclose(() => setTimeout(() => void this.connect(), RETRY_MS));

        await this.connect();
    }

    dismiss(id: number): void {
        this.toasts.update(list => list.filter(toast => toast.id !== id));
    }

    private show(summary: BatchSummary): void {
        const toast: Toast = { id: this.nextId++, summary };
        this.toasts.update(list => [...list, toast]);

        // Good news closes by itself. Problems stay until the user closes them.
        if (summary.infectedFiles.length + summary.failedFiles.length === 0) {
            setTimeout(() => this.dismiss(toast.id), AUTO_CLOSE_MS);
        }
    }

    private async connect(): Promise<void> {
        if (this.connection.state !== HubConnectionState.Disconnected) return;

        try {
            await this.connection.start();
        } catch {
            setTimeout(() => void this.connect(), RETRY_MS);
        }
    }
}
