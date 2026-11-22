import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '../../../../environments/environment.development';
import { PendingDocument, UploadSession } from '../models/upload.model';
import { first, firstValueFrom } from 'rxjs';

@Injectable({
    providedIn: 'root'
})
export class DocumentService {

    private readonly http = inject(HttpClient);
    private readonly baseUrl = `${environment.apiUrl}/documents`;

    pending() : Promise<PendingDocument[]> {
        return firstValueFrom(this.http.get<PendingDocument[]>(`${this.baseUrl}/pending`));
    }

    startSession(documentId: string) : Promise<UploadSession> {
        return firstValueFrom(this.http.post<UploadSession>(`${this.baseUrl}/${documentId}/upload-session`, {}));
    }

    complete(documentId:string) : Promise<unknown> {
        return firstValueFrom(this.http.post(`${this.baseUrl}/${documentId}/complete`, {}));
    }
}
