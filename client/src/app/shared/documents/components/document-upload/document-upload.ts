import {Component, EventEmitter, input, Input, Output} from '@angular/core';
import {DocumentType, DocumentTypeOption, SelectedDocument} from '../../models/document-upload.model';

@Component({
  imports: [ ],
  selector: 'app-document-upload',
  styleUrl: './document-upload.css',
  templateUrl: './document-upload.html',
})
export class DocumentUpload {

    @Input() maxFiles = 50

    @Input() maxFileSizeBytes = 5 * 1024 * 1024 * 1024;

    @Input() allowedExtensions: string[]= [ '.pdf', '.jpg', '.jpeg', '.png', '.doc', '.docx', '.xls', '.xlsx', '.csv', '.txt'];

    @Input() documentTypes: DocumentTypeOption[] = [
        {value: DocumentType.Invoice, label: 'Invoice'},
        {value: DocumentType.PackingList, label: 'Packing List'},
        {value: DocumentType.BillOfLading, label: 'Bill Of Lading'},
        {value: DocumentType.Other, label: 'Other'},
    ];

    @Output() filesChange = new EventEmitter<SelectedDocument[]>();

    selectedFiles: SelectedDocument[] = [];
    selectionErrors: string[]=[];
    
    isDragging= false;

    get acceptAttribute() : string {
        return this.allowedExtensions.join(',');
    }

    get totalSize(): number {
        return this.selectedFiles.reduce((total, item) => total + item.file.size, 0);
    }

    get hasUnassignedTypes() : boolean {
        return this.selectedFiles.some(item=> item.documentType === null);
    }

    onFileSelection(event: Event) : void {
        const input = event.target as HTMLInputElement;

        if (input.files) {
            this.addFiles(Array.from(input.files));
        }

        // Allows selecting the same file again after removal.
        input.value = '';
    }

    onDragOver(event: DragEvent): void {
        event.preventDefault();
        event.stopPropagation();

        this.isDragging = true;
    }

    onDragLeave(event: DragEvent): void {
        event.preventDefault();
        event.stopPropagation();

        this.isDragging = false;
    }

    onDrop(event: DragEvent): void {
        event.preventDefault();
        event.stopPropagation();

        this.isDragging = false;

        if (event.dataTransfer?.files) {
        this.addFiles(Array.from(event.dataTransfer.files));
        }
    }

    addFiles(files: File[]): void {
        this.selectionErrors = [];

        for (const file of files) {
        const error = this.validateFile(file);

        if (error) {
            this.selectionErrors.push(error);
            continue;
        }

        const alreadyExists = this.selectedFiles.some(
            item => this.getFileKey(item.file) === this.getFileKey(file),
        );

        if (alreadyExists) {
            this.selectionErrors.push(
            `${file.name}: File is already selected.`,
            );
            continue;
        }

        if (this.selectedFiles.length >= this.maxFiles) {
            this.selectionErrors.push(
            `Maximum ${this.maxFiles} files are allowed.`,
            );
            break;
        }

        this.selectedFiles = [
            ...this.selectedFiles,
            {
            clientRef: crypto.randomUUID(),
            file,
            documentType: null,
            },
        ];
        }

        this.emitChanges();
    }

    validateFile(file: File): string | null {
        if (file.size <= 0) {
        return `${file.name}: Empty files are not allowed.`;
        }

        if (file.size > this.maxFileSizeBytes) {
        return `${file.name}: File exceeds the maximum allowed size.`;
        }

        const extension = this.getExtension(file.name);

        if (!this.allowedExtensions.includes(extension)) {
        return `${file.name}: File type is not supported.`;
        }

        return null;
    }

    updateDocumentType(clientRef: string, value: string): void {
        const documentType = value === ''
        ? null
        : Number(value) as DocumentType;

        this.selectedFiles = this.selectedFiles.map(item =>
        item.clientRef === clientRef
            ? { ...item, documentType }
            : item,
        );

        this.emitChanges();
    }

    removeFile(clientRef: string): void {
        this.selectedFiles = this.selectedFiles.filter(
        item => item.clientRef !== clientRef,
        );

        this.emitChanges();
    }

    clearFiles(): void {
        this.selectedFiles = [];
        this.selectionErrors = [];

        this.emitChanges();
    }

    private emitChanges(): void {
        this.filesChange.emit([...this.selectedFiles]);
    }

    private getExtension(fileName: string): string {
        const index = fileName.lastIndexOf('.');

        return index >= 0
        ? fileName.substring(index).toLowerCase()
        : '';
    }

    private getFileKey(file: File): string {
        return [
        file.name.toLowerCase(),
        file.size,
        file.lastModified,
        ].join('_');
    }

    formatFileSize(bytes: number): string {
        if (bytes < 1024) {
        return `${bytes} B`;
        }

        if (bytes < 1024 * 1024) {
        return `${(bytes / 1024).toFixed(1)} KB`;
        }

        if (bytes < 1024 * 1024 * 1024) {
        return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
        }

        return `${(bytes / (1024 * 1024 * 1024)).toFixed(2)} GB`;
    }

    getFileIcon(fileName: string): string {
        const extension = this.getExtension(fileName);

        if (extension === '.pdf') return 'PDF';

        if (['.jpg', '.jpeg', '.png'].includes(extension)) {
        return 'IMG';
        }

        if (['.doc', '.docx'].includes(extension)) {
        return 'DOC';
        }

        if (['.xls', '.xlsx', '.csv'].includes(extension)) {
        return 'XLS';
        }

        return 'FILE';
    }
}