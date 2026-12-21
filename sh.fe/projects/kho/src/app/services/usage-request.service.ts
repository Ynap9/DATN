import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IBaseResponse, IBaseResponsePaging, IBaseResponseWithData } from '@app/ui';
import {
    ICreateUsageRequest,
    ICreateUsageRequestResult,
    IFindPagingMyUsageRequest,
    IFindPagingStateUsageRequest,
    IFindPagingUsageRequest,
    IReviewUsageRequestItem,
    IStateReviewUsageRequest,
    IUsageRequest,
    IUsageRequestDetail,
} from '@/models/usage-request.model';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class UsageRequestService {
    api = apiUrl('usage/request');
    http = inject(HttpClient);

    // Multipart: items[i].dossierId / .documentId …
    create(body: ICreateUsageRequest) {
        const formData = new FormData();
        formData.append('kind', String(body.kind));
        formData.append('purpose', body.purpose);
        if (body.researchTopic) formData.append('researchTopic', body.researchTopic);
        formData.append('deliveryMethod', String(body.deliveryMethod));
        if (body.deliveryAddress) formData.append('deliveryAddress', body.deliveryAddress);
        if (body.evidence) formData.append('evidence', body.evidence);
        body.items.forEach((item, index) => {
            Object.entries(item).forEach(([key, value]) => {
                if (value !== null && value !== undefined) formData.append(`items[${index}].${key}`, String(value));
            });
        });
        return this.http.post<IBaseResponseWithData<ICreateUsageRequestResult>>(this.api, formData);
    }

    cancel(id: number) {
        return this.http.post<IBaseResponse>(`${this.api}/${id}/cancel`, {});
    }

    findMyPaging(query: IFindPagingMyUsageRequest) {
        return this.http.get<IBaseResponsePaging<IUsageRequest>>(`${this.api}/my`, { params: { ...query } });
    }

    findPaging(query: IFindPagingUsageRequest) {
        return this.http.get<IBaseResponsePaging<IUsageRequest>>(this.api, { params: { ...query } });
    }

    findStatePaging(query: IFindPagingStateUsageRequest) {
        return this.http.get<IBaseResponsePaging<IUsageRequest>>(`${this.api}/state`, { params: { ...query } });
    }

    findById(id: number) {
        return this.http.get<IBaseResponseWithData<IUsageRequestDetail>>(`${this.api}/${id}`);
    }

    findEvidenceUrl(id: number) {
        return this.http.get<IBaseResponseWithData<string>>(`${this.api}/${id}/evidence-url`);
    }

    reviewItems(id: number, items: IReviewUsageRequestItem[]) {
        return this.http.post<IBaseResponse>(`${this.api}/${id}/review`, { items });
    }

    submitToState(id: number) {
        return this.http.post<IBaseResponse>(`${this.api}/${id}/submit-state`, {});
    }

    stateReview(id: number, body: IStateReviewUsageRequest) {
        return this.http.post<IBaseResponse>(`${this.api}/${id}/state-review`, body);
    }

    submitBatch(id: number) {
        return this.http.post<IBaseResponse>(`${this.api}/${id}/submit-batch`, {});
    }

    approveBatch(id: number, rejectItems: { itemId: number; reason: string }[]) {
        return this.http.post<IBaseResponse>(`${this.api}/${id}/approve-batch`, { rejectItems });
    }

    returnBatch(id: number, reason: string) {
        return this.http.post<IBaseResponse>(`${this.api}/${id}/return-batch`, { reason });
    }

    confirmPaid(id: number) {
        return this.http.post<IBaseResponse>(`${this.api}/${id}/confirm-paid`, {});
    }
}
