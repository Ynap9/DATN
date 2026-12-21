import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IBaseResponse, IBaseResponsePaging, IBaseResponseWithData } from '@app/ui';
import { DownloadService } from '@/core/http/download.service';
import {
    IDisposalExtendForm,
    IDisposalListItem,
    IDisposalScanResult,
    IExportDisposalList,
    IExtendDisposalItem,
    IFindPagingDisposalList,
} from '@/models/disposal-list.model';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({ providedIn: 'root' })
export class DisposalListService {
    api = apiUrl('disposal/list');
    http = inject(HttpClient);
    private readonly _downloadService = inject(DownloadService);

    findPaging(query: IFindPagingDisposalList) {
        return this.http.get<IBaseResponsePaging<IDisposalListItem>>(this.api, { params: { ...query } });
    }

    findYears() {
        return this.http.get<IBaseResponseWithData<number[]>>(`${this.api}/years`);
    }

    scan() {
        return this.http.post<IBaseResponseWithData<IDisposalScanResult>>(`${this.api}/scan`, {});
    }

    updateNote(id: number, note: string) {
        return this.http.put<IBaseResponse>(`${this.api}/${id}/note`, { note });
    }

    findExtendForm(id: number) {
        return this.http.get<IBaseResponseWithData<IDisposalExtendForm>>(`${this.api}/${id}/extend`);
    }

    extend(id: number, body: IExtendDisposalItem) {
        return this.http.post<IBaseResponse>(`${this.api}/${id}/extend`, body);
    }

    retain(id: number, reason: string) {
        return this.http.post<IBaseResponse>(`${this.api}/${id}/retain`, { reason });
    }

    export(query: IExportDisposalList) {
        const params = new URLSearchParams({ year: String(query.year), symbolNo: query.symbolNo, placeName: query.placeName });
        return this._downloadService.get(`${this.api}/file?${params.toString()}`);
    }
}
