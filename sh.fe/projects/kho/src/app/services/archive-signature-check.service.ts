import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IBaseResponsePaging, IBaseResponseWithData } from '@app/ui';
import { IArchiveFileUrl } from '@/models/archive-dossier.model';
import {
    IArchiveDocumentVersion,
    IArchiveSignatureCheckItem,
    IArchiveSignatureCheckRun,
    IFindPagingArchiveSignatureCheckItem,
    IStartArchiveTimestamp,
} from '@/models/archive-signature-check.model';
import { apiUrl } from '@/shared/utils/api-url';

// Kiểm chữ ký định kỳ văn bản trong kho, gia hạn dấu thời gian lưu trữ và lịch sử phiên bản
@Injectable({ providedIn: 'root' })
export class ArchiveSignatureCheckService {
    api = apiUrl('archive/signature-check');
    http = inject(HttpClient);

    start(requestId: string) {
        return this.http.post<IBaseResponseWithData<number>>(`${this.api}/run`, { requestId });
    }

    // Lượt gần nhất kể cả đang chạy / lỗi, hoặc chỉ lượt đã xong; chưa có thì null
    findLatestRun(succeededOnly = false) {
        return this.http.get<IBaseResponseWithData<IArchiveSignatureCheckRun | null>>(`${this.api}/run/latest`, {
            params: { succeededOnly },
        });
    }

    findItemPaging(backgroundTaskId: number, query: IFindPagingArchiveSignatureCheckItem) {
        return this.http.get<IBaseResponsePaging<IArchiveSignatureCheckItem>>(`${this.api}/run/${backgroundTaskId}/item/paging`, {
            params: { ...query },
        });
    }

    // Trả id tác vụ nền gia hạn
    startArchiveTimestamp(body: IStartArchiveTimestamp) {
        return this.http.post<IBaseResponseWithData<number>>(`${this.api}/archive-timestamp`, body);
    }

    findDocumentVersions(documentId: number) {
        return this.http.get<IBaseResponseWithData<IArchiveDocumentVersion[]>>(`${this.api}/document/${documentId}/version`);
    }

    // URL tạm 10 phút của tệp phiên bản cũ, BE ghi nhật ký truy cập mỗi lần lấy
    findVersionFileUrl(versionId: number) {
        return this.http.get<IBaseResponseWithData<IArchiveFileUrl>>(`${this.api}/version/${versionId}/file-url`);
    }
}
