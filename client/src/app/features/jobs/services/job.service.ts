import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { CreateJobRequest, CreateJobResponse, DocumentViewResponse, JobDetailsResponse, JobQueryParameters, ListJobResponse, UpdateJobRequest, UpdateJobResponse } from '../models/job.model';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../../environments/environment.development';

@Injectable({
    providedIn: 'root'
})
export class JobService {
    private http: HttpClient = inject(HttpClient);
    private apiUrl = `${environment.apiUrl}`;

    list(request: JobQueryParameters): Promise<ListJobResponse[]> {
        let params = new HttpParams();

        if (request?.search?.trim()) {
            params = params.set('search', request.search.trim());
        }

        return firstValueFrom(
            this.http.get<ListJobResponse[]>(`${this.apiUrl}/jobs/all-jobs`, { params }));
    }

    getById(id: string): Promise<JobDetailsResponse> {
        return firstValueFrom(
            this.http.get<JobDetailsResponse>(`${this.apiUrl}/jobs/${id}`));
    }

    create(request: CreateJobRequest): Promise<CreateJobResponse> {
        return firstValueFrom(
            this.http.post<CreateJobResponse>(this.apiUrl + '/jobs', request)
        );
    }

    update(id: string, request: UpdateJobRequest): Promise<UpdateJobResponse> {
        return firstValueFrom(
            this.http.put<UpdateJobResponse>(`${this.apiUrl}/jobs/${id}`, request)
        );
    }

    getDocumentViewUrl(jobId: string, documentId: string): Promise<DocumentViewResponse> {
        return firstValueFrom(
            this.http.get<DocumentViewResponse>(`${this.apiUrl}/jobs/${jobId}/documents/${documentId}/view`));
    }

    deleteDocument(jobId: string, documentId: string): Promise<void> {
        return firstValueFrom(
            this.http.delete<void>(
                `${this.apiUrl}/jobs/${jobId}/documents/${documentId}`
            )
        );
    }
}
