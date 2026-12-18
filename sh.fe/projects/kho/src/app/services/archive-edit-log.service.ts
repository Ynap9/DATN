import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IArchiveRestorePreviewItem } from '@/models/archive-edit.model';
import { IBaseResponse, IBaseResponseWithData } from '@app/ui';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class ArchiveEditLogService {
    api = apiUrl('archive/edit-log');
    http = inject(HttpClient);

    previewRestore(id: number) {
        return this.http.get<IBaseResponseWithData<IArchiveRestorePreviewItem[]>>(`${this.api}/${id}/restore-preview`);
    }

    restore(id: number, reason: string) {
        return this.http.post<IBaseResponse>(`${this.api}/${id}/restore`, { reason });
    }
}
