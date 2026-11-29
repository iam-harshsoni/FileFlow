import { Component, computed, effect, inject, OnInit, signal, viewChild } from '@angular/core';
import { DocumentUpload }                                                 from '../../../../shared/documents/components/document-upload/document-upload';
import { DocumentType, SelectedDocument }                                 from '../../../../shared/documents/models/document-upload.model';
import { FormBuilder, ReactiveFormsModule, Validators }                   from '@angular/forms';
import { JobService }                                                     from '../../services/job.service';
import { toSignal }                                                       from '@angular/core/rxjs-interop';
import { map }                                                            from 'rxjs';
import { problemMessage }                                                 from '../../../../shared/http/problem-message';
import { UploadService }                                                  from '../../../../shared/documents/services/upload-service';
import { ActivatedRoute, Router, RouterLink }                                     from '@angular/router';
import { JobDocumentResponse }                                            from '../../models/job.model';
import { NotificationService }                                            from '../../../../shared/notifications/services/notification.service';

@Component({
    imports    : [DocumentUpload, ReactiveFormsModule, RouterLink],
    selector   : 'app-job-form',
    styleUrl   : './job-form.css',
    templateUrl: './job-form.html',
})
export class JobForm implements OnInit {
    private readonly fb             = inject(FormBuilder);
    private readonly jobService     = inject(JobService);
    private readonly documentUpload = viewChild.required(DocumentUpload);
    private readonly uploads        = inject(UploadService);
    private readonly route          = inject(ActivatedRoute);
    private readonly notifications  = inject(NotificationService);
    private readonly router         = inject(Router);

    readonly allowedExtensions = ['.pdf', '.jpg', '.jpeg', '.png', '.doc', '.docx', '.xls', '.xlsx', '.csv', '.txt'];

    readonly form = this.fb.nonNullable.group({
        jobNumber: ['', [Validators.required, Validators.maxLength(50), Validators.pattern(/\S/)]],
        partyName: ['', [Validators.required, Validators.maxLength(200), Validators.pattern(/\S/)]],
    });

    readonly selectedDocuments  = signal<SelectedDocument[]>([]);
    readonly isSubmitting       = signal<boolean>(false);
    readonly serverError        = signal<string | null>(null);
    readonly successMessage     = signal<string | null>(null);
    readonly jobId              = signal<string | null>(null);
    readonly existingDocuments  = signal<JobDocumentResponse[]>([]);
    readonly deletingDocumentId = signal<string | null>(null);
    readonly isLoadingJob       = signal<boolean>(false);
    readonly viewingDocumentId  = signal<string | null>(null);

    readonly isEditMode = computed(() => this.jobId() !== null);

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
            (this.isEditMode() || this.selectedDocuments().length > 0) &&
            this.missingTypeCount() === 0 &&
            !this.isSubmitting() &&
            !this.isLoadingJob()
    );

    private readonly refreshDocuments = effect(() => {
        const summary = this.notifications.batchCompleted();
        const jobId   = this.jobId();

        if (!summary || !jobId) return;

        if (summary.jobId === jobId) {
            void this.loadJob(jobId);
        }
    });

      // Tells the user why the button is disabled.
    readonly submitHint = computed<string | null>(() => {
        if (!this.formValid()) return 'Enter job number and party name.';

        if (!this.isEditMode() && this.selectedDocuments().length === 0) {
            return 'Add at least one document.';
        }

        if (this.missingTypeCount() > 0) {
            return `${this.missingTypeCount()} file(s) still need a document type.`;
        }

        return null;
    });

    ngOnInit(): void {
        const id = this.route.snapshot.paramMap.get('id');
        if (id) {
            this.jobId.set(id);
            void this.loadJob(id);
        }
    }

    private async loadJob(id: string): Promise<void> {
        this.isLoadingJob.set(true);
        this.serverError.set(null);

        try {
            const job = await this.jobService.getById(id);  // fetch existing job
            this.form.patchValue({
                jobNumber: job.jobNo,
                partyName: job.partyName,
            });

            this.form.controls.jobNumber.disable();

            this.existingDocuments.set(job.documents);
        } catch (error) {
            this.serverError.set(problemMessage(error));
        } finally {
            this.isLoadingJob.set(false);
        }
    }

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
        const jobId                    = this.jobId();
        const documents                = this.selectedDocuments();

        const files = documents.map(d => ({
            clientRef   : d.clientRef,
            fileName    : d.file.name,
            contentType : d.file.type,
            sizeBytes   : d.file.size,
            documentType: DocumentType[d.documentType!],
        }));

        this.isSubmitting.set(true);
        this.serverError.set(null);
        this.successMessage.set(null);

        try {
            const response = jobId
                ? await this.jobService.update(jobId, {
                    partyName: partyName.trim(),
                    files
                })
                : await this.jobService.create({
                    jobNo    : jobNumber.trim(),
                    partyName: partyName.trim(),
                    files
                });

            const uploads = response.documents.flatMap(created => {
                const selected = documents.find(
                    d => d.clientRef === created.clientRef
                );

                return selected
                    ? [{
                        documentId: created.documentId,
                        fileName  : created.fileName,
                        file      : selected.file
                    }]
                    :  [];
            });

            if (uploads.length > 0) {
                void this.uploads.add(uploads);
            }

            if (jobId) {
                this.successMessage.set(
                    uploads.length > 0
                        ? `Job ${response.jobNo} updated. ${uploads.length} new file(s) are uploading in the background.`
                        :  `Job ${response.jobNo} updated successfully.`
                );

                this.selectedDocuments.set([]);
                this.documentUpload().clearFiles();

                if (uploads.length > 0) {
                    void this.loadJob(jobId);
                }
            } else {
                this.successMessage.set(
                    `Job ${response.jobNo} created. ${uploads.length} file(s) are uploading in the background.`
                );

                await this.router.navigate(['/jobs', response.jobId, 'edit']);
            }
        } catch (error) {
            this.serverError.set(problemMessage(error));
        } finally {
            this.isSubmitting.set(false);
        }
    }

      // async submit(): Promise<void> {
      //     if (!this.canSubmit()) {
      //         this.form.markAllAsTouched();
      //         return;
      //     }

      //     const { jobNumber, partyName } = this.form.getRawValue();
      //     const documents = this.selectedDocuments();

      //     this.isSubmitting.set(true);
      //     this.serverError.set(null);
      //     this.successMessage.set(null);

      //     try {
      //         const response = await this.jobService.create({
      //             jobNo: jobNumber.trim(),
      //             partyName: partyName.trim(),
      //             files: documents.map(d => ({
      //                 clientRef: d.clientRef,
      //                 fileName: d.file.name,
      //                 contentType: d.file.type,
      //                 sizeBytes: d.file.size,
      //                 documentType: DocumentType[d.documentType!],   // 0 becomes 'Invoice'
      //             })),
      //         });

      //         const uploads = response.documents.flatMap(created => {
      //             const selected = documents.find(d => d.clientRef === created.clientRef);
      //             return selected
      //                 ? [{ documentId: created.documentId, fileName: created.fileName, file: selected.file }]
      //                 : [];
      //         });

      //         // Not awaited on purpose: the form is free right away, uploads run in the background.
      //         void this.uploads.add(uploads);

      //         this.reset();
      //         this.successMessage.set(
      //             `Job ${response.jobNo} created. ${uploads.length} file(s) are uploading in the background.`,
      //         );
      //     } catch (error) {
      //         this.serverError.set(problemMessage(error));
      //     } finally {
      //         this.isSubmitting.set(false);
      //     }
      // }

    async viewDocument(document: JobDocumentResponse): Promise<void> {
        const jobId = this.jobId();

        if (!jobId || document.status !== 'Clean') return;

          // Open a blank tab immediately to avoid popup blocking.
        const popup = window.open('', '_blank');

        if (!popup) {
            this.serverError.set('Please allow popups to view documents.');
            return;
        }

        this.viewingDocumentId.set(document.documentId);
        this.serverError.set(null);

        try {
            const response = await this.jobService.getDocumentViewUrl(
                jobId,
                document.documentId
            );

            popup.location.href = response.url;
            popup.opener        = null;
        } catch (error) {
            popup.close();
            this.serverError.set(problemMessage(error));
        } finally {
            this.viewingDocumentId.set(null);
        }
    }

    async deleteDocument(document: JobDocumentResponse): Promise<void> {
        const jobId = this.jobId();

        if (!jobId || this.deletingDocumentId()) return;

        const confirmed = window.confirm(
            `Are you sure you want to delete "${document.fileName}"?`
        );

        if (!confirmed) return;

        this.deletingDocumentId.set(document.documentId);
        this.serverError.set(null);

        try {
            await this.jobService.deleteDocument(
                jobId,
                document.documentId
            );

            this.existingDocuments.update(documents =>
                documents.filter(d => d.documentId !== document.documentId)
            );

            this.successMessage.set('Document deleted successfully.');
        } catch (error) {
            this.serverError.set(problemMessage(error));
        } finally {
            this.deletingDocumentId.set(null);
        }
    }

    reset(): void {
        this.serverError.set(null);
        this.form.reset();
        this.documentUpload().clearFiles();
    }
}
