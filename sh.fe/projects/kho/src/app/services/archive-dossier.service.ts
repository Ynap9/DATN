import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import {
    IArchiveDossier,
    IArchiveDossierDetail,
    IArchiveDossierDocument,
    IArchiveDuplicate,
    IArchiveFileUrl,
    IArchiveTree,
    IDecideArchiveDuplicate,
    IFindPagingArchiveDossier,
} from '@/models/archive-dossier.model';
import { IArchiveEditLog, IArchiveRebuildAip, IMoveArchiveDossierGroup, IUpdateArchiveDossier } from '@/models/archive-edit.model';
import { IBaseRequestPaging, IBaseResponse, IBaseResponsePaging, IBaseResponseWithData } from '@app/ui';
import { DownloadService } from '@/core/http/download.service';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class ArchiveDossierService {
    api = apiUrl('archive/dossier');
    http = inject(HttpClient);
    private readonly _downloadService = inject(DownloadService);

    findTree() {
        return this.http.get<IBaseResponseWithData<IArchiveTree>>(`${this.api}/tree`);
    }

    findPaging(query: IFindPagingArchiveDossier) {
        return this.http.get<IBaseResponsePaging<IArchiveDossier>>(`${this.api}/paging`, { params: { ...query } });
    }

    findById(id: number) {
        return this.http.get<IBaseResponseWithData<IArchiveDossierDetail>>(`${this.api}/${id}`);
    }

    findDocuments(id: number, query: IBaseRequestPaging) {
        return this.http.get<IBaseResponsePaging<IArchiveDossierDocument>>(`${this.api}/${id}/documents`, { params: { ...query } });
    }

    // URL tạm 10 phút: lấy mới mỗi lần mở, không lưu
    findDocumentFileUrl(documentId: number) {
        return this.http.get<IBaseResponseWithData<IArchiveFileUrl>>(`${this.api}/document/${documentId}/file-url`);
    }

    findAipUrl(id: number) {
        return this.http.get<IBaseResponseWithData<IArchiveFileUrl>>(`${this.api}/${id}/aip-url`);
    }

    // PDF lịch sử hồ sơ (NĐ 113 Đ21.1); lỗi nghiệp vụ BE trả JSON thay cho tệp
    exportHistory(id: number) {
        return this._downloadService.get(`${this.api}/${id}/history-export`);
    }

    findDuplicate(id: number) {
        return this.http.get<IBaseResponseWithData<IArchiveDuplicate>>(`${this.api}/${id}/duplicate`);
    }

    decideDuplicate(id: number, body: IDecideArchiveDuplicate) {
        return this.http.post<IBaseResponse>(`${this.api}/${id}/duplicate-decision`, body);
    }

    update(id: number, body: IUpdateArchiveDossier) {
        return this.http.put<IBaseResponse>(`${this.api}/${id}`, body);
    }

    findEditLogs(id: number) {
        return this.http.get<IBaseResponseWithData<IArchiveEditLog[]>>(`${this.api}/${id}/edit-logs`);
    }

    // Trả số hồ sơ đã chuyển (hồ sơ đã ở nhóm đích bỏ qua)
    moveGroup(body: IMoveArchiveDossierGroup) {
        return this.http.post<IBaseResponseWithData<number>>(`${this.api}/move-group`, body);
    }

    rebuildAip(id: number) {
        return this.http.post<IBaseResponseWithData<IArchiveRebuildAip>>(`${this.api}/${id}/rebuild-aip`, {});
    }
}
