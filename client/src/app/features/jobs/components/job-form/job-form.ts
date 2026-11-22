import { Component, computed, inject, signal, viewChild } from '@angular/core';
import { DocumentUpload } from '../../../../shared/documents/components/document-upload/document-upload';
import { DocumentType, SelectedDocument } from '../../../../shared/documents/models/document-upload.model';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { JobService } from '../../services/job.service';
import { toSignal } from '@angular/core/rxjs-interop';
import { map } from 'rxjs';
import { problemMessage } from '../../../../shared/http/problem-message';
import { UploadService } from '../../../../shared/documents/services/upload-service';

@Component({
    imports    : [DocumentUpload, ReactiveFormsModule],
    selector   : 'app-job-form',
    styleUrl   : './job-form.css',
    templateUrl: './job-form.html',
})
export class JobForm {
    private readonly fb             = inject(FormBuilder);
    private readonly jobService     = inject(JobService);
    private readonly documentUpload = viewChild.required(DocumentUpload);
    private readonly uploads        = inject(UploadService);

    readonly allowedExtensions = ['.pdf', '.jpg', '.jpeg', '.png', '.doc', '.docx', '.xls', '.xlsx', '.csv', '.txt'];

    readonly form = this.fb.nonNullable.group({
        jobNumber: ['', [Validators.required, Validators.maxLength(50), Validators.pattern(/\S/)]],
        partyName: ['', [Validators.required, Validators.maxLength(200), Validators.pattern(/\S/)]],
    });

    readonly selectedDocuments = signal<SelectedDocument[]>([]);
    readonly isSubmitting      = signal<boolean>(false);
    readonly serverError       = signal<string | null>(null);
    readonly successMessage    = signal<string | null>(null);

    private readonly formValid = toSignal(
        this.form.statusChanges.pipe(map(status => status === 'VALID')),
        { initialValue: this.form.valid },
    );

    private readonly missingTypeCount = computed(
        () => this.selectedDocuments().filter(d => d.documentType === null).length,
    );

    readonly canSubmit = computed(
        () => 
            this.formValid() &&
            this.selectedDocuments().length > 0 &&
            this.missingTypeCount() === 0 &&
            !this.isSubmitting(),
    );

      // Tells the user why the button is disabled.
    readonly submitHint = computed<string | null>(() => {
        if (!this.formValid()) return 'Enter job number and party name.';
        if (this.selectedDocuments().length === 0) return 'Add at least one document.';
        if (this.missingTypeCount() > 0) {
            return `${this.missingTypeCount()} file(s) still need a document type.`;
        }
        return null;
    });

    onFilesChanged(files: SelectedDocument[]): void {
        this.selectedDocuments.set(files);
        this.successMessage.set(null);
    }

    showError(name: 'jobNumber' | 'partyName'): boolean {
        const control = this.form.controls[name];
        return control.invalid && (control.touched || control.dirty);
    }

    async submit(): Promise<void> {
        if (!this.canSubmit()) {
            this.form.markAllAsTouched();
            return;
        }

        const { jobNumber, partyName } = this.form.getRawValue();
        const documents                = this.selectedDocuments();

        this.isSubmitting.set(true);
        this.serverError.set(null);
        this.successMessage.set(null);

        try {
            const response = await this.jobService.create({
                jobNo    : jobNumber.trim(),
                partyName: partyName.trim(),
                files    : documents.map(d => ({
                    clientRef   : d.clientRef,
                    fileName    : d.file.name,
                    contentType : d.file.type,
                    sizeBytes   : d.file.size,
                    documentType: DocumentType[d.documentType!],   // 0 becomes 'Invoice'
                })),
            });

            const uploads = response.documents.flatMap(created => {
                const selected = documents.find(d => d.clientRef === created.clientRef);
                return selected
                    ? [{ documentId: created.documentId, fileName: created.fileName, file: selected.file }]
                    : [];
            });

            // Not awaited on purpose: the form is free right away, uploads run in the background.
            void this.uploads.add(uploads);

            this.reset();
            this.successMessage.set(
                `Job ${response.jobNo} created. ${uploads.length} file(s) are uploading in the background.`,
            );
        } catch (error) {
            this.serverError.set(problemMessage(error));
        } finally {
            this.isSubmitting.set(false);
        }
    }

    reset(): void {
        this.serverError.set(null);
        this.form.reset();
        this.documentUpload().clearFiles();
    }
}
