import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IBaseResponse, IBaseResponsePaging, IBaseResponseWithData } from '@app/ui';
import {
    IApproveSubmission,
    IFindPagingApproval,
    IMinutesFileUrl,
    IReturnZip,
    IViewAgencyMinutes,
    IViewApprovalRegistration,
    IViewMinutes,
} from '@/models/submission-approval.model';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({ providedIn: 'root' })
export class SubmissionApprovalService {
    api = apiUrl('submission/approval');
    http = inject(HttpClient);

    findPaging(query: IFindPagingApproval) {
        return this.http.get<IBaseResponsePaging<IViewApprovalRegistration>>(`${this.api}/paging`, { params: { ...query } });
    }

    approve(id: number, body: IApproveSubmission) {
        return this.http.post<IBaseResponse>(`${this.api}/${id}/approve`, body);
    }

    sendBack(id: number, reason: string) {
        return this.http.post<IBaseResponse>(`${this.api}/${id}/send-back`, { reason });
    }

    findMinutes(id: number) {
        return this.http.get<IBaseResponseWithData<IViewMinutes[]>>(`${this.api}/${id}/minutes`);
    }

    saveMinutesInput(minutesId: number, values: Record<string, string | null>) {
        return this.http.put<IBaseResponseWithData<IViewMinutes>>(`${this.api}/minutes/${minutesId}/input`, { values });
    }

    // Không truyền kind: sinh mọi văn bản chưa ký
    generateMinutes(id: number, kind?: number) {
        const params: Record<string, number> = kind ? { kind } : {};
        return this.http.post<IBaseResponseWithData<IViewMinutes[]>>(`${this.api}/${id}/minutes/generate`, {}, { params });
    }

    findMinutesFileUrl(minutesId: number, version: number) {
        return this.http.get<IBaseResponseWithData<IMinutesFileUrl>>(`${this.api}/minutes/${minutesId}/file`, { params: { version } });
    }

    createSigningBatch(minutesIds: number[], templateId: number) {
        return this.http.post<IBaseResponseWithData<number>>(`${this.api}/minutes/signing-batch`, { minutesIds, templateId });
    }

    findAgencyMinutes(id: number) {
        return this.http.get<IBaseResponseWithData<IViewAgencyMinutes[]>>(`${this.api}/${id}/agency-minutes`);
    }

    uploadAgencySigned(minutesId: number, file: File) {
        const formData = new FormData();
        formData.append('file', file);
        return this.http.post<IBaseResponse>(`${this.api}/minutes/${minutesId}/agency-signed`, formData);
    }

    findReturnZip(id: number) {
        return this.http.get<IBaseResponseWithData<IReturnZip>>(`${this.api}/${id}/return-zip`);
    }

    requestReturnZip(id: number) {
        return this.http.post<IBaseResponseWithData<IReturnZip>>(`${this.api}/${id}/return-zip`, {});
    }
}
