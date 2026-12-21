import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IBaseResponsePaging } from '@app/ui';
import { DownloadService } from '@/core/http/download.service';
import { IExportLedger, IFindPagingLedger, ILedgerRow } from '@/models/ledger.model';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class LedgerService {
    api = apiUrl('usage/ledger');
    http = inject(HttpClient);
    private readonly _downloadService = inject(DownloadService);

    // path: reader, read-request, copy-request, auth
    findPaging(path: string, query: IFindPagingLedger) {
        return this.http.get<IBaseResponsePaging<ILedgerRow>>(`${this.api}/${path}`, { params: { ...query } });
    }

    // Lỗi (thiếu địa danh, quá trần) BE trả JSON thay cho tệp
    export(query: IExportLedger) {
        const params = new HttpParams({ fromObject: { ...query } });
        return this._downloadService.get(`${this.api}/export?${params.toString()}`);
    }
}
