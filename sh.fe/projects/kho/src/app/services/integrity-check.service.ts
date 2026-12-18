import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IBaseResponse, IBaseResponsePaging, IBaseResponseWithData } from '@app/ui';
import { DownloadService } from '@/core/http/download.service';
import {
    IFindPagingIntegrityCheckError,
    IFindPagingIntegrityCheckRun,
    IFondsCheckStatus,
    IIntegrityCheckError,
    IIntegrityCheckPlan,
    IIntegrityCheckPlanDetail,
    IIntegrityCheckRun,
    IIntegrityCheckRunDetail,
    ISaveIntegrityCheckPlan,
    IStartIntegrityCheckRun,
} from '@/models/integrity-check.model';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class IntegrityCheckService {
    api = apiUrl('archive/integrity');
    http = inject(HttpClient);
    private readonly _downloadService = inject(DownloadService);

    findPlans() {
        return this.http.get<IBaseResponseWithData<IIntegrityCheckPlan[]>>(`${this.api}/plan`);
    }

    // Năm chưa lập kế hoạch trả data null
    findPlanByYear(year: number) {
        return this.http.get<IBaseResponseWithData<IIntegrityCheckPlanDetail | null>>(`${this.api}/plan/${year}`);
    }

    savePlan(body: ISaveIntegrityCheckPlan) {
        return this.http.post<IBaseResponseWithData<number>>(`${this.api}/plan`, body);
    }

    findFondsStatus() {
        return this.http.get<IBaseResponseWithData<IFondsCheckStatus[]>>(`${this.api}/fonds-status`);
    }

    findRunPaging(query: IFindPagingIntegrityCheckRun) {
        return this.http.get<IBaseResponsePaging<IIntegrityCheckRun>>(`${this.api}/run`, { params: { ...query } });
    }

    startRun(body: IStartIntegrityCheckRun) {
        return this.http.post<IBaseResponseWithData<number>>(`${this.api}/run`, body);
    }

    findRun(id: number) {
        return this.http.get<IBaseResponseWithData<IIntegrityCheckRunDetail>>(`${this.api}/run/${id}`);
    }

    findRunErrors(id: number, query: IFindPagingIntegrityCheckError) {
        return this.http.get<IBaseResponsePaging<IIntegrityCheckError>>(`${this.api}/run/${id}/error`, { params: { ...query } });
    }

    markErrorFixed(errorId: number, note: string) {
        return this.http.put<IBaseResponse>(`${this.api}/error/${errorId}/fixed`, { note });
    }

    saveProposal(id: number, proposal: string | null) {
        return this.http.put<IBaseResponse>(`${this.api}/run/${id}/proposal`, { proposal });
    }

    // Thành công trả PDF; lỗi BE vẫn trả JSON ApiResponse nên nhận blob rồi xét content-type
    downloadReport(id: number) {
        return this._downloadService.get(this.reportUrl(id));
    }

    reportUrl(id: number) {
        return `${this.api}/run/${id}/report`;
    }
}
