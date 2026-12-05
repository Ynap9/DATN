import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import {
    IFindDashboard,
    IFindLeaderDashboard,
    IViewAdminDashboard,
    IViewDataDashboard,
    IViewLeaderDashboard,
    IViewQaDashboard,
} from '@/models/dashboard.model';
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

    // projectId bỏ trống = mọi dự án mình là Leader
    findLeader(query: IFindLeaderDashboard) {
        const { projectId, ...range } = query;
        return this.http.get<IBaseResponseWithData<IViewLeaderDashboard>>(`${this.api}/leader`, {
            params: projectId ? { ...range, projectId } : range,
        });
    }

    findData(query: IFindDashboard) {
        return this.http.get<IBaseResponseWithData<IViewDataDashboard>>(`${this.api}/data`, { params: { ...query } });
    }

    findQa(query: IFindDashboard) {
        return this.http.get<IBaseResponseWithData<IViewQaDashboard>>(`${this.api}/qa`, { params: { ...query } });
    }
}
