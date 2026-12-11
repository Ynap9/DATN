import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IFindQaTicket, IQaSampleTicket, IQaSamplingConfig, IUpdateQaSamplingConfig } from '@/models/qa-assignment.model';
import { IBaseResponse, IBaseResponsePaging, IBaseResponseWithData } from '@/shared/models/request-paging.base.models';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class QaAssignmentService {
    api = apiUrl('construction/qa-assignment');
    http = inject(HttpClient);

    findConfig(projectId: number) {
        return this.http.get<IBaseResponseWithData<IQaSamplingConfig>>(`${this.api}/config`, { params: { projectId } });
    }

    updateConfig(body: IUpdateQaSamplingConfig) {
        return this.http.put<IBaseResponse>(`${this.api}/config`, body);
    }

    // statuses gửi thành nhiều tham số cùng tên (statuses=A&statuses=B)
    findTicketPaging(query: IFindQaTicket) {
        const params = Object.fromEntries(Object.entries(query).filter(([, value]) => value !== undefined && value !== null && value !== ''));
        return this.http.get<IBaseResponsePaging<IQaSampleTicket>>(`${this.api}/ticket/paging`, { params });
    }

    // Bốc mẫu phiếu chờ; trả chi tiết phiếu (không dùng ở FE nên để IBaseResponse)
    sample(ticketId: number) {
        return this.http.post<IBaseResponse>(`${this.api}/ticket/${ticketId}/sample`, {});
    }
}
