import { HttpClient } from '@angular/common/http';
import { inject, Injectable, Service } from '@angular/core';
import { CreateJobRequest, CreateJobResponse } from '../models/job.model';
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
}
