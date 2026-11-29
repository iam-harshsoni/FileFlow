export type DocumentStatus =
	| 'Pending'
	| 'Uploading'
	| 'Uploaded'
	| 'Scanning'
	| 'Clean'
	| 'Infected'
	| 'Failed'
	| 'Expired';

export interface CreateJobFileRequest {
	clientRef   : string;
	fileName    : string;
	contentType : string;
	sizeBytes   : number;
	documentType: string;  // enum name, for example 'Invoice'
}

export interface CreateJobRequest {
	jobNo    : string;
	partyName: string;
	files    : CreateJobFileRequest[];
}

export interface CreatedDocument {
	documentId  : string;
	clientRef   : string;
	fileName    : string;
	documentType: string;
	status      : DocumentStatus;
}

export interface CreateJobResponse {
	jobId    : string;
	jobNo    : string;
	batchId  : string;
	documents: CreatedDocument[];
}

export interface JobQueryParameters{
    search: string
}

export interface ListJobResponse {
	id         : string;
	jobNo         : string;
	partyName     : string;
	totalDocuments: number;
}

export interface UpdateJobRequest {
    partyName: string;
    files    : CreateJobFileRequest[];
}

export interface UpdateJobResponse {
	jobId    : string;
	jobNo    : string;
	batchId  : string;
	documents: CreatedDocument[];
}

export interface JobDetailsResponse {
  jobId: string,
  jobNo: string,
  partyName: string,
  documents: JobDocumentResponse[];
}

export interface JobDocumentResponse{
  documentId: string,
  fileName: string,
  documentType: string,
  sizeBytes: number,
  status: DocumentStatus
}

export interface DocumentViewResponse {
    url: string;
    expiresAtUtc: string;
}
