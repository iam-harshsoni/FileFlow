import { Injectable, Renderer2, Service } from '@angular/core';

const DB_NAME = 'upload-center';
const STORE = 'files';

// Keeps the copy of each file in the browser until its upload is fineshed.
// so an interrupted upload can continue after a crash or a restart.

@Injectable({
    providedIn: 'root'
})

export class FileStoreService {
    private db? : Promise<IDBDatabase>;

    async put(documentId : string, file: File) : Promise<void> {
        await this.run('readwrite', store=>store.put(file, documentId))
    }

    get(documentId:string) : Promise<File | undefined> {
        return this.run('readonly', store => store.get(documentId));
    }

    async remove(documentId:  string) : Promise<void> {
        return this.run('readwrite', store => store.delete(documentId));
    }

    async keys(): Promise<string[]> {
        const keys = await this.run('readonly', store => store.getAllKeys());
        return keys.map(String);
    }

    private open() : Promise<IDBDatabase> {
        this.db ??= new Promise<IDBDatabase>((resolve, reject) => {
            const request = indexedDB.open(DB_NAME, 1);

            request.onupgradeneeded = () => request.result.createObjectStore(STORE);
            request.onsuccess =() => resolve(request.result);
            request.onerror = () => reject(request.error);
        });

        return this.db;
    }

    private async run<T> (
        mode: IDBTransactionMode,
        action : (store: IDBObjectStore) => IDBRequest<T>,
    ):Promise<T> {

        const db = await this.open();

        return new Promise<T>((resolve, reject) => {
            const transaction = db.transaction(STORE, mode);
            const request = action(transaction.objectStore(STORE));

            transaction.oncomplete = () => resolve(request.result);
            transaction.onerror = () => reject(transaction.error);
            transaction.onabort = () => reject(transaction.error)
        });
    }
}
