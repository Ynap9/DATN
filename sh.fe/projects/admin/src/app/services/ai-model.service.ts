import { HttpClient, HttpContext } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { SKIP_ERROR_TOAST } from '@/core/http/http-context';
import { IAiModelDetail, ICreateAiModel, IFindPagingAiModel, IUpdateAiModel, IViewAiModel } from '@/models/ai-model.model';
import { IBaseResponse, IBaseResponsePaging, IBaseResponseWithData } from '@/shared/models/request-paging.base.models';
import { apiUrl } from '@/shared/utils/api-url';

// API ghi trả HTTP 400 khi sai định dạng DTO: tắt toast câu chung để dialog tự báo
const WRITE_CONTEXT = () => new HttpContext().set(SKIP_ERROR_TOAST, true);

@Injectable({
    providedIn: 'root',
})
export class AiModelService {
    api = apiUrl('ai/model');
    http = inject(HttpClient);

    findPaging(query: IFindPagingAiModel) {
        const params = Object.fromEntries(Object.entries(query).filter(([, value]) => value !== undefined && value !== null && value !== ''));
        return this.http.get<IBaseResponsePaging<IViewAiModel>>(`${this.api}/paging`, { params });
    }

    findById(id: number) {
        return this.http.get<IBaseResponseWithData<IAiModelDetail>>(`${this.api}/${id}`);
    }

    create(body: ICreateAiModel) {
        return this.http.post<IBaseResponseWithData<number>>(this.api, body, { context: WRITE_CONTEXT() });
    }

    update(id: number, body: IUpdateAiModel) {
        return this.http.put<IBaseResponse>(`${this.api}/${id}`, body, { context: WRITE_CONTEXT() });
    }

    remove(id: number) {
        return this.http.delete<IBaseResponse>(`${this.api}/${id}`);
    }
}
