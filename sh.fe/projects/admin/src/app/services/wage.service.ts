import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IExportWage, IFindWage, IViewWagePaging } from '@/models/wage.model';
import { IBaseResponseWithData } from '@/shared/models/request-paging.base.models';
import { apiUrl } from '@/shared/utils/api-url';
import { toQueryParams } from '@/shared/utils/query-params';

@Injectable({
    providedIn: 'root',
})
export class WageService {
    api = apiUrl('operation/project');
    http = inject(HttpClient);

    findPaging(projectId: number, query: IFindWage) {
        return this.http.get<IBaseResponseWithData<IViewWagePaging>>(`${this.api}/${projectId}/wage/paging`, { params: toQueryParams(query) });
    }

    // Chỉ Admin / SuperAdmin; người khác BE trả JSON lỗi trong blob
    exportExcelUrl(projectId: number, query: IExportWage) {
        const params = new HttpParams({ fromObject: toQueryParams(query) });
        return `${this.api}/${projectId}/wage/export-excel?${params.toString()}`;
    }
}
