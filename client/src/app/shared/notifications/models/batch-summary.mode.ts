export interface FileProblem {
    fileName: string;
    reason  : string;
}

export interface BatchSummary {
    batchId       : string;
    jobId         : string;
    jobNo         : string;
    totalFiles    : number;
    succeededFiles: number;
    infectedFiles : FileProblem[];
    failedFiles   : FileProblem[];
}