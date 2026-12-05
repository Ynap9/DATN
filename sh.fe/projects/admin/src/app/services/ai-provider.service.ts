import { HttpClient, HttpContext } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { SKIP_ERROR_TOAST } from '@/core/http/http-context';
import { IAiProviderApiKeyResult, IAiProviderDetail, ICreateAiProvider, IFindPagingAiProvider, IUpdateAiProvider, IViewAiProvider } from '@/models/ai-provider.model';
import { IBaseResponse, IBaseResponsePaging, IBaseResponseWithData } from '@/shared/models/request-paging.base.models';
import { apiUrl } from '@/shared/utils/api-url';

// API ghi trả HTTP 400 khi sai định dạng DTO: tắt toast câu chung để dialog tự báo
const WRITE_CONTEXT = () => new HttpContext().set(SKIP_ERROR_TOAST, true);

@Injectable({
    providedIn: 'root',
})
export class AiProviderService {
    api = apiUrl('ai/provider');
    http = inject(HttpClient);

    findPaging(query: IFindPagingAiProvider) {
        const params = this.toParams(query);
        return this.http.get<IBaseResponsePaging<IViewAiProvider>>(`${this.api}/paging`, { params });
    }

    findById(id: number) {
        return this.http.get<IBaseResponseWithData<IAiProviderDetail>>(`${this.api}/${id}`);
    }

    create(body: ICreateAiProvider) {
        return this.http.post<IBaseResponseWithData<number>>(this.api, body, { context: WRITE_CONTEXT() });
    }

    update(id: number, body: IUpdateAiProvider) {
        return this.http.put<IBaseResponse>(`${this.api}/${id}`, body, { context: WRITE_CONTEXT() });
    }

    updateApiKey(id: number, apiKey: string | null) {
        return this.http.put<IBaseResponseWithData<IAiProviderApiKeyResult>>(`${this.api}/${id}/api-key`, { apiKey }, { context: WRITE_CONTEXT() });
    }

    remove(id: number) {
        return this.http.delete<IBaseResponse>(`${this.api}/${id}`);
    }

    apiKeyDownloadUrl(id: number) {
        return `${this.api}/${id}/api-key/download`;
    }

    // Bỏ tham số rỗng để BE không nhận chuỗi rỗng
    private toParams<T extends object>(query: T) {
        return Object.fromEntries(Object.entries(query).filter(([, value]) => value !== undefined && value !== null && value !== ''));
    }
}
