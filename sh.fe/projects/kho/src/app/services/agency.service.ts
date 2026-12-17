import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import {
    IAgencySelect,
    ICreateAgency,
    ICreateAgencyAccount,
    IFindPagingAgency,
    IUpdateAgency,
    IViewAgency,
    IViewAgencyAccount,
    IViewAgencyDetail,
} from '@/models/agency.model';
import { IBaseResponse, IBaseResponsePaging, IBaseResponseWithData } from '@app/ui';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class AgencyService {
    api = apiUrl('category/agency');
    http = inject(HttpClient);

    findPaging(query: IFindPagingAgency) {
        return this.http.get<IBaseResponsePaging<IViewAgency>>(this.api, { params: { ...query } });
    }

    findById(id: number) {
        return this.http.get<IBaseResponseWithData<IViewAgencyDetail>>(`${this.api}/${id}`);
    }

    // Ô chọn cơ quan ở màn khác; mặc định chỉ cơ quan đang hoạt động
    findForSelect(includeInactive = false) {
        return this.http.get<IBaseResponseWithData<IAgencySelect[]>>(`${this.api}/select`, { params: { includeInactive } });
    }

    create(body: ICreateAgency) {
        return this.http.post<IBaseResponse>(this.api, body);
    }

    update(body: IUpdateAgency) {
        return this.http.put<IBaseResponse>(this.api, body);
    }

    changeStatus(id: number, status: number) {
        return this.http.put<IBaseResponse>(`${this.api}/${id}/status`, { status });
    }

    findAccounts(id: number) {
        return this.http.get<IBaseResponseWithData<IViewAgencyAccount[]>>(`${this.api}/${id}/accounts`);
    }

    createAccount(id: number, body: ICreateAgencyAccount) {
        return this.http.post<IBaseResponse>(`${this.api}/${id}/accounts`, body);
    }
}
