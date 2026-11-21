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