import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IBaseResponseWithData } from '@app/ui';
import { DownloadService } from '@/core/http/download.service';
import { IDashboardActivity, IDashboardAttention, IDashboardPeriod, IDashboardSummary } from '@/models/dashboard.model';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class DashboardService {
    api = apiUrl('core/dashboard');
    http = inject(HttpClient);
    private readonly _downloadService = inject(DownloadService);

    findSummary() {
        return this.http.get<IBaseResponseWithData<IDashboardSummary>>(`${this.api}/summary`);
    }

    findAttention() {
        return this.http.get<IBaseResponseWithData<IDashboardAttention[]>>(`${this.api}/attention`);
    }

    findActivity(period: IDashboardPeriod) {
        return this.http.get<IBaseResponseWithData<IDashboardActivity>>(`${this.api}/activity`, { params: { ...period } });
    }

    // Lỗi (khoảng ngày sai, quá 1 năm) BE trả JSON thay cho tệp
    export(period: IDashboardPeriod) {
        const params = new HttpParams({ fromObject: { ...period } });
        return this._downloadService.get(`${this.api}/export?${params.toString()}`);
    }
}
