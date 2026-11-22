import { HttpErrorResponse } from '@angular/common/http';
import { computed, inject, Injectable, signal, effect } from '@angular/core';
import { DocumentService } from './document.service';
import { FileStoreService } from './file-store.service';
import { NewUpload, UploadItem, UploadState } from '../models/upload.model';
import { problemMessage } from '../../http/problem-message';

const MAX_ATTEMPTS = 8;
const AUTO_CLOSE_MS = 5000;

  // Same rule as the server: index padded to 6 digits, then Base64.
const blockId = (index: number) => btoa(String(index).padStart(6, '0'));

  // 400, 404 and 409 from our API will not get better by retrying.
const isPermanent = (error: unknown) =>  error instanceof HttpErrorResponse && [400, 404, 409].includes(error.status);
const delay       = (ms: number) => new Promise<void>(resolve => setTimeout(resolve, ms));

@Injectable({
    providedIn: 'root'
})

export class UploadService {

    private readonly api = inject(DocumentService);
    private readonly store = inject(FileStoreService);

    private readonly queue: { item: UploadItem; file: File }[] = [];
    private running = false;

    readonly items = signal<UploadItem[]>([]);
    readonly doneCount = computed(() => this.items().filter(i => i.state() === 'done').length);
    readonly activeCount = computed(
        () => this.items().filter(i => !['done', 'failed'].includes(i.state())).length,
    );
    
    constructor() {
        // Ask the browser before the tab is closed while files are still uploading.
        window.addEventListener('beforeunload', event => {
            if (this.activeCount() > 0) event.preventDefault();
        });

        effect(onCleanup => {
            const items = this.items();
            if (items.length === 0 || !items.every(item => item.state() === 'done')) return;

            const timer = setTimeout(() => this.clearFinished(), AUTO_CLOSE_MS);

            // A new file arrives during the countdown: the timer is cancelled.
            onCleanup(() => clearTimeout(timer));
        });
    }

    clearFinished(): void {
        this.items.update(list => list.filter(item => !['done', 'failed'].includes(item.state())));
    }

    // Called right after the job is created. Saves each file in the browser, then uploads it.
    async add(uploads: NewUpload[]): Promise<void> {
        for (const upload of uploads) {
            const item = this.createItem(upload.documentId, upload.fileName);

            try {
                await this.store.put(upload.documentId, upload.file);
            } catch {
                // Storage is full or blocked. Upload still works, but cannot resume after a restart.
                item.message.set('This file will not resume after a browser restart.');
            }

            this.enqueue(item, upload.file);
        }
    }

    // Called when the app starts. Continues uploads that were interrupted.
  async resume(): Promise<void> {
    try {
      void navigator.storage?.persist?.();   // asks the browser not to evict our files

      const pending = await this.api.pending();
      const pendingIds = new Set(pending.map(d => d.documentId));

      // Privacy: remove stored files that no longer belong to a pending document.
      for (const key of await this.store.keys()) {
        if (!pendingIds.has(key) && !this.isTracked(key)) await this.forget(key);
      }

      for (const doc of pending) {
        if (this.isTracked(doc.documentId)) continue;

        const file = await this.store.get(doc.documentId);
        const item = this.createItem(doc.documentId, doc.fileName);

        // The size check makes sure it is the same file the server is waiting for.
        if (file && file.size === doc.sizeBytes) {
          this.enqueue(item, file);
        } else {
          this.fail(item, 'File not found on this device. Please upload it again.');
        }
      }
    } catch {
      // Server not reachable. This runs again on the next page load.
    }
  }

  private isTracked(documentId: string): boolean {
    return this.items().some(i => i.documentId === documentId);
  }

  private createItem(documentId: string, fileName: string): UploadItem {
    const item: UploadItem = {
      documentId,
      fileName,
      attempts: 0,
      state: signal<UploadState>('queued'),
      percent: signal(0),
      message: signal(''),
    };
    this.items.update(list => [...list, item]);
    return item;
  }

  private enqueue(item: UploadItem, file: File): void {
    this.queue.push({ item, file });
    void this.pump();
  }

  // One file at a time.
  private async pump(): Promise<void> {
    if (this.running) return;
    this.running = true;

    try {
      while (this.queue.length > 0) {
        const next = this.queue.shift()!;
        await this.run(next.item, next.file);
      }
    } finally {
      this.running = false;
    }
  }

  private async run(item: UploadItem, file: File): Promise<void> {
    while (true) {
      try {
        item.state.set('uploading');
        await this.uploadOnce(item, file);

        item.percent.set(100);
        item.state.set('done');
        await this.forget(item.documentId);
        return;
      } catch (error) {
        if (isPermanent(error)) {
          this.fail(item, problemMessage(error));
          await this.forget(item.documentId);
          return;
        }

        if (++item.attempts > MAX_ATTEMPTS) {
          // The file stays in the browser. It continues on the next page load.
          this.fail(item, 'Upload stopped. Reload the page to continue.');
          return;
        }

        item.state.set('retrying');
        await delay(Math.min(30_000, 1000 * 2 ** item.attempts));
      }
    }
  }

  // Start (or restart) from the server's list of finished blocks.
  // A new SAS comes with every call, so an expired SAS is fixed by simply calling this again.
  private async uploadOnce(item: UploadItem, file: File): Promise<void> {
    const session = await this.api.startSession(item.documentId);
    if (!session.sasUrl) return;   // already uploaded

    const done = new Set(session.uploadedBlocks);
    item.percent.set(Math.floor((done.size / session.blockCount) * 100));

    for (let index = 0; index < session.blockCount; index++) {
      if (done.has(index)) continue;

      const start = index * session.blockSizeBytes;
      await this.putBlock(session.sasUrl, index, file.slice(start, start + session.blockSizeBytes));

      done.add(index);
      item.attempts = 0;   // progress was made, so start counting failures again
      item.percent.set(Math.floor((done.size / session.blockCount) * 100));
    }

    await this.api.complete(item.documentId);
  }

  // Plain fetch on purpose. HttpClient interceptors must never add our API token to a storage request.
  private async putBlock(sasUrl: string, index: number, block: Blob): Promise<void> {
    const url = `${sasUrl}&comp=block&blockid=${encodeURIComponent(blockId(index))}`;
    const response = await fetch(url, { method: 'PUT', body: block });

    if (!response.ok) {
      throw new Error(`Block ${index} failed with status ${response.status}`);
    }
  }

  private fail(item: UploadItem, message: string): void {
    item.message.set(message);
    item.state.set('failed');
  }

  // Cleaning up is best effort. A leftover file is removed on the next app start.
  private forget(documentId: string): Promise<void> {
    return this.store.remove(documentId).catch(() => undefined);
  }
}
