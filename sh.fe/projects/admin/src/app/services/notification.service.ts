import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IFindPagingMyNotification, INotification, IReturnedSubmission } from '@/models/notification.model';
import { IBaseResponsePaging, IBaseResponseWithData } from '@/shared/models/request-paging.base.models';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class NotificationService {
    api = apiUrl('core/notification');
    http = inject(HttpClient);

    findMyPaging(query: IFindPagingMyNotification) {
        return this.http.get<IBaseResponsePaging<INotification>>(`${this.api}/my/paging`, { params: this.toParams(query) });
    }

    countMyUnread() {
        return this.http.get<IBaseResponseWithData<number>>(`${this.api}/my/unread-count`);
    }

    // Trả số chưa đọc còn lại
    markRead(id: number) {
        return this.http.post<IBaseResponseWithData<number>>(`${this.api}/${id}/read`, null);
    }

    markAllRead() {
        return this.http.post<IBaseResponseWithData<number>>(`${this.api}/my/read-all`, null);
    }

    findReturnedSubmissions(id: number) {
        return this.http.get<IBaseResponseWithData<IReturnedSubmission[]>>(`${this.api}/${id}/returned-submissions`);
    }

    // Bỏ tham số rỗng để BE không nhận chuỗi rỗng / "undefined"
    private toParams<T extends object>(query: T) {
        return Object.fromEntries(Object.entries(query).filter(([, value]) => value !== undefined && value !== null && value !== ''));
    }
}
