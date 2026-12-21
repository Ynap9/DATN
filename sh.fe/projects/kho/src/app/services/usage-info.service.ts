import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IBaseResponse, IBaseResponseWithData } from '@app/ui';
import {
    IApproveUsageInfoResult,
    ICreateUsageInfoRequest,
    ICreateUsageRequestResult,
    IReviewUsageInfoResult,
    IUsageInfoCatalogOptions,
} from '@/models/usage-request.model';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class UsageInfoService {
    api = apiUrl('usage/info');
    http = inject(HttpClient);

    findCatalogFieldOptions() {
        return this.http.get<IBaseResponseWithData<IUsageInfoCatalogOptions>>(`${this.api}/catalog-field`);
    }

    create(body: ICreateUsageInfoRequest) {
        return this.http.post<IBaseResponseWithData<ICreateUsageRequestResult>>(this.api, body);
    }

    review(id: number, agree: boolean, reason: string | null) {
        return this.http.post<IBaseResponseWithData<IReviewUsageInfoResult>>(`${this.api}/${id}/review`, { agree, reason });
    }

    uploadResult(id: number, file: File | null, extras: File[], removeExtraObjectKeys: string[], note: string | null) {
        const formData = new FormData();
        if (file) formData.append('file', file);
        extras.forEach((extra) => formData.append('extras', extra));
        removeExtraObjectKeys.forEach((key) => formData.append('removeExtraObjectKeys', key));
        if (note) formData.append('note', note);
        return this.http.post<IBaseResponse>(`${this.api}/${id}/result`, formData);
    }

    findResultFileUrl(id: number, objectKey?: string) {
        return this.http.get<IBaseResponseWithData<string>>(`${this.api}/${id}/result-url`, { params: objectKey ? { objectKey } : {} });
    }

    submitResult(id: number) {
        return this.http.post<IBaseResponse>(`${this.api}/${id}/submit-result`, {});
    }

    approveResult(id: number, templateId: number | null) {
        return this.http.post<IBaseResponseWithData<IApproveUsageInfoResult>>(`${this.api}/${id}/approve-result`, { templateId });
    }

    returnResult(id: number, reason: string) {
        return this.http.post<IBaseResponse>(`${this.api}/${id}/return-result`, { reason });
    }

    createSigningBatch(id: number, templateId: number) {
        return this.http.post<IBaseResponseWithData<{ signingBatchId: number }>>(`${this.api}/${id}/signing-batch`, { templateId });
    }

    deliverPaper(id: number) {
        return this.http.post<IBaseResponse>(`${this.api}/${id}/deliver-paper`, {});
    }
}
