export enum DocumentType {
  Invoice      = 0,
  PackingList  = 1,
  BillOfLading = 2,
  Other        = 3,
}

export interface DocumentTypeOption {
  value: DocumentType;
  label: string;
}

export interface SelectedDocument {
  clientRef   : string;
  file        : File;
  documentType: DocumentType | null;
}
