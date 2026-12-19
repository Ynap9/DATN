import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IBaseRequestPaging, IBaseResponse, IBaseResponsePaging, IBaseResponseWithData } from '@app/ui';
import { DownloadService } from '@/core/http/download.service';
import { IDecideArchiveDuplicate } from '@/models/archive-dossier.model';
import {
    IFindPagingReceive,
    IProcessReport,
    IReceiveSummary,
    IReviewDocument,
    IReviewDossier,
    ISaveProcessReport,
    IViewReceiveDocument,
    IViewReceiveDossier,
    IViewReceiveRegistration,
} from '@/models/submission-receive.model';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({ providedIn: 'root' })
export class SubmissionReceiveService {
    api = apiUrl('submission/receive');
    http = inject(HttpClient);
    private readonly _downloadService = inject(DownloadService);

    findPaging(query: IFindPagingReceive) {
        return this.http.get<IBaseResponsePaging<IViewReceiveRegistration>>(`${this.api}/paging`, { params: { ...query } });
    }

    findSummary(id: number) {
        return this.http.get<IBaseResponseWithData<IReceiveSummary>>(`${this.api}/${id}/summary`);
    }

    receive(id: number) {
        return this.http.post<IBaseResponse>(`${this.api}/${id}/receive`, {});
    }

    findDossiers(id: number, query: IBaseRequestPaging) {
        return this.http.get<IBaseResponsePaging<IViewReceiveDossier>>(`${this.api}/${id}/dossiers`, { params: { ...query } });
    }

    findDocuments(dossierId: number) {
        return this.http.get<IBaseResponseWithData<IViewReceiveDocument[]>>(`${this.api}/dossier/${dossierId}/documents`);
    }

    reviewDocuments(dossierId: number, items: IReviewDocument[]) {
        return this.http.put<IBaseResponse>(`${this.api}/dossier/${dossierId}/documents/review`, { items });
    }

    reviewDossier(dossierId: number, body: IReviewDossier) {
        return this.http.put<IBaseResponse>(`${this.api}/dossier/${dossierId}/review`, body);
    }

    decideDuplicate(dossierId: number, body: IDecideArchiveDuplicate) {
        return this.http.post<IBaseResponse>(`${this.api}/dossier/${dossierId}/duplicate-decision`, body);
    }

    findReport(id: number) {
        return this.http.get<IBaseResponseWithData<IProcessReport>>(`${this.api}/${id}/report`);
    }

    saveReport(id: number, body: ISaveProcessReport) {
        return this.http.put<IBaseResponse>(`${this.api}/${id}/report`, body);
    }

    // DOCX dựng lại mỗi lần tải; lỗi nghiệp vụ BE trả JSON thay cho tệp
    exportReport(id: number) {
        return this._downloadService.get(`${this.api}/${id}/report/file`);
    }

    submit(id: number) {
        return this.http.post<IBaseResponse>(`${this.api}/${id}/submit`, {});
    }
}
