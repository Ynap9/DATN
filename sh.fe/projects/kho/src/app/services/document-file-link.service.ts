import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IDocumentFileFlag, ISetOriginalDocument, ISharedFile } from '@/models/document-file-link.model';
import { IBaseResponse, IBaseResponseWithData } from '@app/ui';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class DocumentFileLinkService {
    api = apiUrl('archive/file-link');
    http = inject(HttpClient);

    findSharedFlags(dossierId: number) {
        return this.http.get<IBaseResponseWithData<IDocumentFileFlag[]>>(`${this.api}/dossier/${dossierId}`);
    }

    findShared(documentId: number) {
        return this.http.get<IBaseResponseWithData<ISharedFile>>(`${this.api}/document/${documentId}`);
    }

    setOriginal(documentId: number, body: ISetOriginalDocument) {
        return this.http.post<IBaseResponse>(`${this.api}/document/${documentId}`, body);
    }
}
