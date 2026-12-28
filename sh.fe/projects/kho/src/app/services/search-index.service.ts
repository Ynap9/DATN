import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IBaseResponse, IBaseResponsePaging, IBaseResponseWithData } from '@app/ui';
import { IFindPagingSearchIndexError, ISearchIndexError, ISearchIndexStatus } from '@/models/search-index.model';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({ providedIn: 'root' })
export class SearchIndexService {
    api = apiUrl('core/search-index');
    http = inject(HttpClient);

    findStatus() {
        return this.http.get<IBaseResponseWithData<ISearchIndexStatus>>(`${this.api}/status`);
    }

    findErrorPaging(query: IFindPagingSearchIndexError) {
        return this.http.get<IBaseResponsePaging<ISearchIndexError>>(`${this.api}/error/paging`, { params: { ...query } });
    }

    // Trả id tác vụ nền
    startRebuild(requestId: string) {
        return this.http.post<IBaseResponseWithData<number>>(`${this.api}/rebuild`, { requestId });
    }

    retry(dossierId: number) {
        return this.http.post<IBaseResponse>(`${this.api}/error/${dossierId}/retry`, {});
    }
}
