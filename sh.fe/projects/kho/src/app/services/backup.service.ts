import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IBaseRequestPaging, IBaseResponse, IBaseResponsePaging, IBaseResponseWithData } from '@app/ui';
import { DownloadService } from '@/core/http/download.service';
import {
    IBackupFileUrl,
    IBackupIncident,
    IBackupRun,
    IBackupRunFileError,
    IFindPagingBackupIncident,
    IFindPagingBackupRun,
    IRecordDatabaseRestore,
    IRestoreBackupFiles,
    ISaveBackupIncident,
    IStartBackup,
    IUpdateBackupRunReport,
} from '@/models/backup.model';
import { apiUrl } from '@/shared/utils/api-url';

// Sao lưu bộ thứ hai, sự cố và phục hồi. Các API tải tệp: lỗi nghiệp vụ BE trả JSON thay cho tệp
@Injectable({ providedIn: 'root' })
export class BackupService {
    api = apiUrl('archive/backup');
    http = inject(HttpClient);
    private readonly _downloadService = inject(DownloadService);

    findRunPaging(query: IFindPagingBackupRun) {
        return this.http.get<IBaseResponsePaging<IBackupRun>>(`${this.api}/run/paging`, { params: { ...query } });
    }

    findRun(id: number) {
        return this.http.get<IBaseResponseWithData<IBackupRun>>(`${this.api}/run/${id}`);
    }

    findRunFileErrors(id: number, query: IBaseRequestPaging) {
        return this.http.get<IBaseResponsePaging<IBackupRunFileError>>(`${this.api}/run/${id}/errors`, { params: { ...query } });
    }

    start(body: IStartBackup) {
        return this.http.post<IBaseResponseWithData<number>>(`${this.api}/run`, body);
    }

    updateRunReport(id: number, body: IUpdateBackupRunReport) {
        return this.http.put<IBaseResponse>(`${this.api}/run/${id}/report`, body);
    }

    // Link tạm tải tệp .bak để phục hồi CSDL bằng SQL Server ngoài hệ thống
    findDatabaseFileUrl(id: number) {
        return this.http.get<IBaseResponseWithData<IBackupFileUrl>>(`${this.api}/run/${id}/database-url`);
    }

    exportRunReport(id: number) {
        return this._downloadService.get(`${this.api}/run/${id}/report-export`);
    }

    exportLog(fromDate: string, toDate: string) {
        return this._downloadService.get(`${this.api}/log-export?${new HttpParams({ fromObject: { fromDate, toDate } })}`);
    }

    exportProcessZip(fromDate: string, toDate: string) {
        return this._downloadService.get(`${this.api}/process-zip?${new HttpParams({ fromObject: { fromDate, toDate } })}`);
    }

    exportQuarterReport(year: number, quarter: number) {
        return this._downloadService.get(`${this.api}/quarter-export?${new HttpParams({ fromObject: { year, quarter } })}`);
    }

    findIncidentPaging(query: IFindPagingBackupIncident) {
        return this.http.get<IBaseResponsePaging<IBackupIncident>>(`${this.api}/incident/paging`, { params: { ...query } });
    }

    findIncident(id: number) {
        return this.http.get<IBaseResponseWithData<IBackupIncident>>(`${this.api}/incident/${id}`);
    }

    createIncident(body: ISaveBackupIncident) {
        return this.http.post<IBaseResponseWithData<number>>(`${this.api}/incident`, body);
    }

    updateIncident(id: number, body: ISaveBackupIncident) {
        return this.http.put<IBaseResponse>(`${this.api}/incident/${id}`, body);
    }

    // Lượt Đạt gần nhất trước thời điểm sự cố; không có thì null
    suggestRestoreRun(id: number) {
        return this.http.get<IBaseResponseWithData<IBackupRun | null>>(`${this.api}/incident/${id}/suggest-run`);
    }

    restoreFiles(id: number, body: IRestoreBackupFiles) {
        return this.http.post<IBaseResponseWithData<number>>(`${this.api}/incident/${id}/restore`, body);
    }

    recordDatabaseRestore(id: number, body: IRecordDatabaseRestore) {
        return this.http.put<IBaseResponse>(`${this.api}/incident/${id}/database-restore`, body);
    }

    exportIncidentReport(id: number) {
        return this._downloadService.get(`${this.api}/incident/${id}/report-export`);
    }
}
