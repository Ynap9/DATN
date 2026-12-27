import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IBaseResponsePaging, IBaseResponseWithData } from '@app/ui';
import { DownloadService } from '@/core/http/download.service';
import { IFindPagingPublicDossier, IPublicDocument, IPublicDocumentType, IPublicDossierDetail, IPublicFonds, IPublicTopic, IViewPublicDossier } from '@/models/archive-search.model';
import { IFindPagingFullText, IFullTextDocument } from '@/models/full-text-search.model';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({ providedIn: 'root' })
export class ArchiveSearchService {
    api = apiUrl('usage/search');
    http = inject(HttpClient);
    private readonly _downloadService = inject(DownloadService);

    search(query: IFindPagingPublicDossier) {
        return this.http.get<IBaseResponsePaging<IViewPublicDossier>>(this.api, { params: { ...query } });
    }

    searchFullText(query: IFindPagingFullText) {
        return this.http.get<IBaseResponsePaging<IFullTextDocument>>(`${this.api}/full-text`, { params: { ...query } });
    }

    suggest(keyword: string) {
        return this.http.get<IBaseResponseWithData<string[]>>(`${this.api}/suggest`, { params: { keyword } });
    }

    findDossier(id: number) {
        return this.http.get<IBaseResponseWithData<IPublicDossierDetail>>(`${this.api}/${id}`);
    }

    findDocuments(dossierId: number) {
        return this.http.get<IBaseResponseWithData<IPublicDocument[]>>(`${this.api}/${dossierId}/documents`);
    }

    findTopics() {
        return this.http.get<IBaseResponseWithData<IPublicTopic[]>>(`${this.api}/topics`);
    }

    findFonds() {
        return this.http.get<IBaseResponseWithData<IPublicFonds[]>>(`${this.api}/fonds`);
    }

    findDocumentTypes() {
        return this.http.get<IBaseResponseWithData<IPublicDocumentType[]>>(`${this.api}/document-types`);
    }

    // Bản đọc là luồng PDF; lỗi (mức mục lục, thiếu tệp gốc) BE trả JSON thay cho tệp
    readingCopy(documentId: number) {
        return this._downloadService.get(`${this.api}/document/${documentId}/reading-copy`);
    }
}
