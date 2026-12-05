import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IFindDashboard, IViewAdminDashboard } from '@/models/dashboard.model';
import { IBaseResponseWithData } from '@/shared/models/request-paging.base.models';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class DashboardService {
    api = apiUrl('operation/dashboard');
    http = inject(HttpClient);

    findAdmin(query: IFindDashboard) {
        return this.http.get<IBaseResponseWithData<IViewAdminDashboard>>(`${this.api}/admin`, { params: { ...query } });
    }
}
