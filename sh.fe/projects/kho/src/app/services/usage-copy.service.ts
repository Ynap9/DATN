import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IBaseResponse, IBaseResponseWithData } from '@app/ui';
import { DownloadService } from '@/core/http/download.service';
import { IUsageCopy, IUsageCopyTaskResult } from '@/models/usage-copy.model';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class UsageCopyService {
    api = apiUrl('usage/copy');
    http = inject(HttpClient);
    private readonly _downloadService = inject(DownloadService);

    findByRequest(requestId: number) {
        return this.http.get<IBaseResponseWithData<IUsageCopy[]>>(`${this.api}/request/${requestId}`);
    }

    issueCopies(requestId: number, itemIds: number[]) {
        return this.http.post<IBaseResponseWithData<IUsageCopyTaskResult>>(`${this.api}/issue`, { requestId, itemIds });
    }

    buildDip(requestId: number, itemIds: number[]) {
        return this.http.post<IBaseResponseWithData<IUsageCopyTaskResult>>(`${this.api}/dip`, { requestId, itemIds });
    }

    // Tạo lại tệp của bản đang chờ ký, giữ số xác thực
    reissueCopies(requestId: number, copyIds: number[]) {
        return this.http.post<IBaseResponseWithData<IUsageCopyTaskResult>>(`${this.api}/reissue`, { requestId, copyIds });
    }

    packageDip(copyIds: number[]) {
        return this.http.post<IBaseResponseWithData<IUsageCopyTaskResult>>(`${this.api}/dip/package`, { copyIds });
    }

    createSigningBatch(copyIds: number[], templateId: number) {
        return this.http.post<IBaseResponseWithData<{ signingBatchId: number }>>(`${this.api}/signing-batch`, { copyIds, templateId });
    }

    markPaperIssued(requestId: number, itemIds: number[], note: string | null) {
        return this.http.post<IBaseResponse>(`${this.api}/paper`, { requestId, itemIds, note });
    }

    // Luồng PDF bản đọc; lỗi nghiệp vụ là JSON trong blob
    openReadingCopy(documentId: number) {
        return this._downloadService.get(`${this.api}/read/${documentId}`);
    }

    downloadUrl(id: number) {
        return `${this.api}/${id}/download`;
    }

    download(id: number) {
        return this._downloadService.get(this.downloadUrl(id));
    }
}
