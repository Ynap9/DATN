import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IBaseResponseWithData } from '@app/ui';
import { DownloadService } from '@/core/http/download.service';
import { IProcessDossier, IProcessDossierFile, IProcessDossierZip, ISubmissionReportResult } from '@/models/submission-dossier.model';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({ providedIn: 'root' })
export class SubmissionDossierService {
    api = apiUrl('submission/process-dossier');
    http = inject(HttpClient);
    private readonly _downloadService = inject(DownloadService);

    findById(id: number) {
        return this.http.get<IBaseResponseWithData<IProcessDossier>>(`${this.api}/${id}`);
    }

    // Lỗi nghiệp vụ BE trả JSON thay cho tệp
    downloadFile(id: number, file: IProcessDossierFile) {
        let params = new HttpParams().set('group', file.group);
        const refId = file.minutesId ?? file.attachmentId;
        if (refId) params = params.set('refId', refId);
        return this._downloadService.get(`${this.api}/${id}/file?${params.toString()}`);
    }

    findZip(id: number) {
        return this.http.get<IBaseResponseWithData<IProcessDossierZip>>(`${this.api}/${id}/zip`);
    }

    requestZip(id: number) {
        return this.http.post<IBaseResponseWithData<IProcessDossierZip>>(`${this.api}/${id}/zip`, {});
    }

    sendReport(id: number) {
        return this.http.post<IBaseResponseWithData<ISubmissionReportResult>>(`${this.api}/${id}/report`, {});
    }
}
