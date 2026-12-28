import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IBaseResponsePaging, IBaseResponseWithData } from '@app/ui';
import { DownloadService } from '@/core/http/download.service';
import { IFindPagingSearchKeyword, ISearchKeywordUser, IViewSearchKeyword } from '@/models/search-keyword.model';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({ providedIn: 'root' })
export class SearchKeywordService {
    api = apiUrl('usage/search-keyword');
    http = inject(HttpClient);
    private readonly _downloadService = inject(DownloadService);

    findPaging(query: IFindPagingSearchKeyword) {
        return this.http.get<IBaseResponsePaging<IViewSearchKeyword>>(`${this.api}/paging`, { params: { ...query } });
    }

    findUsers() {
        return this.http.get<IBaseResponseWithData<ISearchKeywordUser[]>>(`${this.api}/users`);
    }

    // Xuất theo cùng bộ lọc; lỗi (quá trần, khoảng ngày sai) BE trả JSON thay cho tệp
    export(query: Omit<IFindPagingSearchKeyword, 'pageNumber' | 'pageSize'>) {
        const params = new HttpParams({ fromObject: { ...query } });
        return this._downloadService.get(`${this.api}/export?${params.toString()}`);
    }
}
