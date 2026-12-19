import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IBaseResponsePaging, IBaseResponseWithData } from '@app/ui';
import { DownloadService } from '@/core/http/download.service';
import { IAccessLogUser, IFindPagingAccessLog, IViewAccessLog } from '@/models/access-log.model';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({ providedIn: 'root' })
export class AccessLogService {
    api = apiUrl('usage/access-log');
    http = inject(HttpClient);
    private readonly _downloadService = inject(DownloadService);

    findPaging(query: IFindPagingAccessLog) {
        return this.http.get<IBaseResponsePaging<IViewAccessLog>>(`${this.api}/paging`, { params: { ...query } });
    }

    findUsers() {
        return this.http.get<IBaseResponseWithData<IAccessLogUser[]>>(`${this.api}/users`);
    }

    // Xuất theo cùng bộ lọc; lỗi (quá trần, khoảng ngày sai) BE trả JSON thay cho tệp
    export(query: Omit<IFindPagingAccessLog, 'pageNumber' | 'pageSize'>) {
        const params = new HttpParams({ fromObject: { ...query } });
        return this._downloadService.get(`${this.api}/export?${params.toString()}`);
    }
}
