import { WritableSignal } from "@angular/core";

export interface PendingDocument {
    documentId : string;
    jobId      : string;
    jobNo      : string;
    batchId    : string;
    fileName   : string;
    contentType: string;
    sizeBytes  : number;
    status     : string;
}

export interface UploadSession {
    documentId    : string;
    status        : string;
    sasUrl        : string | null;  // null means the file is already uploaded
    blockSizeBytes: number;
    blockCount    : number;
    uploadedBlocks: number[];
}

export interface NewUpload {
    documentId: string;
    fileName  : string;
    file      : File;
}

export type UploadState = 'queued' | 'uploading' | 'retrying' | 'done' | 'failed';

  // what the screen shows for one file.
export interface UploadItem {
    documentId: string;
    fileName  : string;
    attempts  : number;
    state     : WritableSignal<UploadState>;
    percent: WritableSignal<number>;
    message  : WritableSignal<string>;
}