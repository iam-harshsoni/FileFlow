import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { CreateJobRequest, CreateJobResponse, JobQueryParameters, ListJobResponse } from '../models/job.model';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../../environments/environment.development';

@Injectable({
    providedIn: 'root'
})
export class JobService {
    private http: HttpClient = inject(HttpClient);
    private apiUrl = `${environment.apiUrl}`;

    create(request : CreateJobRequest) : Promise<CreateJobResponse> {
        return firstValueFrom(
            this.http.post<CreateJobResponse>(this.apiUrl + '/jobs', request)
        );
    }

    getById(id: string): Promise<UpdateJobRequest> {
        return this.http.get<UpdateJobRequest>(`${this.apiUrl}/${id}`);
    }

    list(request : JobQueryParameters) : Promise<ListJobResponse[]> {
        let params = new HttpParams();

        if (request?.search?.trim()) {
            params = params.set('search', request.search.trim());
        }

        return firstValueFrom(this.http.get<ListJobResponse[]>(`${this.apiUrl}/jobs/all-jobs`, {params}));
    }
}
