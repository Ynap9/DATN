import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IBaseResponse, IBaseResponsePaging, IBaseResponseWithData } from '@app/ui';
import {
    IApprovePublishRequestResult,
    ICreatePublishRequest,
    ICreatePublishRequestResult,
    IFindPagingPublishRequest,
    IPublishRequest,
    IPublishRequestDetail,
} from '@/models/publish-request.model';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class PublishRequestService {
    api = apiUrl('usage/publish');
    http = inject(HttpClient);

    findPaging(query: IFindPagingPublishRequest) {
        return this.http.get<IBaseResponsePaging<IPublishRequest>>(this.api, { params: { ...query } });
    }

    findById(id: number) {
        return this.http.get<IBaseResponseWithData<IPublishRequestDetail>>(`${this.api}/${id}`);
    }

    create(body: ICreatePublishRequest) {
        return this.http.post<IBaseResponseWithData<ICreatePublishRequestResult>>(this.api, body);
    }

    approve(id: number, note: string | null) {
        return this.http.post<IBaseResponseWithData<IApprovePublishRequestResult>>(`${this.api}/${id}/approve`, { note });
    }

    reject(id: number, note: string) {
        return this.http.post<IBaseResponse>(`${this.api}/${id}/reject`, { note });
    }
}
