import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IArchiveDocumentSearchResult, IArchiveDocumentType, IArchiveFilterField, ISearchArchiveDocument } from '@/models/archive-document.model';
import { IArchiveDocumentForEdit, IArchiveEditLog, IUpdateArchiveDocument } from '@/models/archive-edit.model';
import { IFindPagingFullText, IFullTextDocument } from '@/models/full-text-search.model';
import { IBaseResponse, IBaseResponsePaging, IBaseResponseWithData } from '@app/ui';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class ArchiveDocumentService {
    api = apiUrl('archive/document');
    http = inject(HttpClient);

    search(body: ISearchArchiveDocument) {
        return this.http.post<IBaseResponseWithData<IArchiveDocumentSearchResult>>(`${this.api}/search`, body);
    }

    searchFullText(query: IFindPagingFullText) {
        return this.http.get<IBaseResponsePaging<IFullTextDocument>>(`${this.api}/full-text`, { params: { ...query } });
    }

    suggest(keyword: string) {
        return this.http.get<IBaseResponseWithData<string[]>>(`${this.api}/suggest`, { params: { keyword } });
    }

    // Không gửi loại văn bản thì chỉ trường TT05 dùng chung
    findFilterFields(documentTypeId: number | null) {
        return this.http.get<IBaseResponseWithData<IArchiveFilterField[]>>(`${this.api}/filter-fields`, {
            params: documentTypeId ? { documentTypeId } : {},
        });
    }

    findDocumentTypes() {
        return this.http.get<IBaseResponseWithData<IArchiveDocumentType[]>>(`${this.api}/document-types`);
    }

    findForEdit(id: number) {
        return this.http.get<IBaseResponseWithData<IArchiveDocumentForEdit>>(`${this.api}/${id}/edit`);
    }

    update(id: number, body: IUpdateArchiveDocument) {
        return this.http.put<IBaseResponse>(`${this.api}/${id}`, body);
    }

    findEditLogs(id: number) {
        return this.http.get<IBaseResponseWithData<IArchiveEditLog[]>>(`${this.api}/${id}/edit-logs`);
    }
}
