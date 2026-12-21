import { HttpClient, HttpContext } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IBaseResponse, IBaseResponsePaging, IBaseResponseWithData } from '@app/ui';
import { SKIP_AUTH } from '@/core/http/http-context';
import { IFindPagingReader, IReader, IReaderDetail, ISaveReaderInfo, IUpdateReader } from '@/models/reader.model';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class ReaderService {
    api = apiUrl('usage/reader');
    http = inject(HttpClient);

    // Không cần đăng nhập
    register(info: ISaveReaderInfo, attachment: File | null) {
        const formData = new FormData();
        Object.entries(info).forEach(([key, value]) => {
            if (value !== null && value !== undefined && value !== '') formData.append(key, String(value));
        });
        if (attachment) formData.append('attachment', attachment);
        return this.http.post<IBaseResponse>(`${this.api}/register`, formData, { context: new HttpContext().set(SKIP_AUTH, true) });
    }

    findPaging(query: IFindPagingReader) {
        return this.http.get<IBaseResponsePaging<IReader>>(this.api, { params: { ...query } });
    }

    findById(id: number) {
        return this.http.get<IBaseResponseWithData<IReaderDetail>>(`${this.api}/${id}`);
    }

    findAttachmentUrl(id: number) {
        return this.http.get<IBaseResponseWithData<string>>(`${this.api}/${id}/attachment-url`);
    }

    approve(id: number, organizationScope: number) {
        return this.http.post<IBaseResponse>(`${this.api}/${id}/approve`, { organizationScope });
    }

    reject(id: number, reason: string) {
        return this.http.post<IBaseResponse>(`${this.api}/${id}/reject`, { reason });
    }

    update(id: number, body: IUpdateReader) {
        return this.http.put<IBaseResponse>(`${this.api}/${id}`, body);
    }
}
