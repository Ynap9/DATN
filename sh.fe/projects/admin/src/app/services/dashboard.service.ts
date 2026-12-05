import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import {
    IFindCostProjects,
    IFindCostUsers,
    IFindDashboard,
    IFindLeaderDashboard,
    IViewAdminDashboard,
    IViewCostProject,
    IViewCostProjectPaging,
    IViewCostSummary,
    IViewCostUser,
    IViewCostUserPaging,
    IViewDataDashboard,
    IViewLeaderDashboard,
    IViewQaDashboard,
} from '@/models/dashboard.model';
import { IBaseResponseWithData } from '@/shared/models/request-paging.base.models';
import { apiUrl } from '@/shared/utils/api-url';
import { toQueryParams } from '@/shared/utils/query-params';

@Injectable({
    providedIn: 'root',
})
export class DashboardService {
    api = apiUrl('operation/dashboard');
    http = inject(HttpClient);

    findAdmin(query: IFindDashboard) {
        return this.http.get<IBaseResponseWithData<IViewAdminDashboard>>(`${this.api}/admin`, { params: { ...query } });
    }

    findCostSummary() {
        return this.http.get<IBaseResponseWithData<IViewCostSummary>>(`${this.api}/costs/summary`);
    }

    findCostProjects(query: IFindCostProjects) {
        return this.http.get<IBaseResponseWithData<IViewCostProjectPaging>>(`${this.api}/costs/projects`, { params: toQueryParams(query) });
    }

    findCostProject(projectId: number) {
        return this.http.get<IBaseResponseWithData<IViewCostProject>>(`${this.api}/costs/projects/${projectId}`);
    }

    findCostUsers(query: IFindCostUsers) {
        return this.http.get<IBaseResponseWithData<IViewCostUserPaging>>(`${this.api}/costs/users`, { params: toQueryParams(query) });
    }

    findCostUser(userId: string, role: string) {
        return this.http.get<IBaseResponseWithData<IViewCostUser>>(`${this.api}/costs/users/${userId}`, { params: { role } });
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
