import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IBaseResponsePaging } from '@app/ui';
import { DownloadService } from '@/core/http/download.service';
import { IFindPagingSubmissionDue, IViewSubmissionDue } from '@/models/submission-due.model';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({ providedIn: 'root' })
export class SubmissionDueService {
    api = apiUrl('submission/due');
    http = inject(HttpClient);
    private readonly _downloadService = inject(DownloadService);

    findPaging(query: IFindPagingSubmissionDue) {
        return this.http.get<IBaseResponsePaging<IViewSubmissionDue>>(`${this.api}/paging`, { params: { ...query } });
    }

    // Xuất mọi dòng khớp bộ lọc; lỗi nghiệp vụ BE trả JSON thay cho tệp
    export(query: IFindPagingSubmissionDue) {
        return this._downloadService.get(`${this.api}/export?${new HttpParams({ fromObject: { ...query } }).toString()}`);
    }
}
