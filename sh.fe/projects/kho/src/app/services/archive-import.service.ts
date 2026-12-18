import { HttpClient, HttpContext } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { SKIP_ERROR_TOAST } from '@/core/http/http-context';
import { IArchiveImport, ICreateArchiveImportResult, IFondsForImport } from '@/models/accession.model';
import { IBaseResponseWithData } from '@app/ui';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class ArchiveImportService {
    api = apiUrl('archive/import');
    fondsApi = apiUrl('archive/fonds');
    http = inject(HttpClient);

    // Chỉ phông Mở mới nạp được
    findFondsForImport() {
        return this.http.get<IBaseResponseWithData<IFondsForImport[]>>(`${this.fondsApi}/open-for-import`);
    }

    // observe 'events' + reportProgress để hiện % tải lên; requestId giữ nguyên khi bấm lại để BE trả lần nộp cũ
    create(fondsId: number, agencyId: number, files: File[], requestId: string) {
        const formData = new FormData();
        formData.append('FondsId', String(fondsId));
        formData.append('AgencyId', String(agencyId));
        formData.append('RequestId', requestId);
        files.forEach((file) => formData.append('Files', file));
        return this.http.post<IBaseResponseWithData<ICreateArchiveImportResult>>(this.api, formData, {
            reportProgress: true,
            observe: 'events',
            context: new HttpContext().set(SKIP_ERROR_TOAST, true),
        });
    }

    findById(accessionId: number) {
        return this.http.get<IBaseResponseWithData<IArchiveImport>>(`${this.api}/${accessionId}`);
    }
}
