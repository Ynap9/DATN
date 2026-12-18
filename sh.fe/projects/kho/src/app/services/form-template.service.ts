import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IFindPagingFormTemplate, IPreviewFormTemplate, IUpdateFormTemplateTexts, IViewFormTemplate, IViewFormTemplateDetail } from '@/models/form-template.model';
import { IBaseResponse, IBaseResponsePaging, IBaseResponseWithData } from '@app/ui';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class FormTemplateService {
    api = apiUrl('category/form-template');
    http = inject(HttpClient);

    findPaging(query: IFindPagingFormTemplate) {
        return this.http.get<IBaseResponsePaging<IViewFormTemplate>>(`${this.api}/paging`, { params: { ...query } });
    }

    findByCode(code: string) {
        return this.http.get<IBaseResponseWithData<IViewFormTemplateDetail>>(`${this.api}/${code}`);
    }

    updateTexts(code: string, body: IUpdateFormTemplateTexts) {
        return this.http.put<IBaseResponse>(`${this.api}/${code}/texts`, body);
    }

    // Thành công trả PDF; lỗi BE vẫn trả JSON ApiResponse nên nhận blob rồi xét content-type
    preview(code: string, body: IPreviewFormTemplate) {
        return this.http.post(`${this.api}/${code}/preview`, body, { responseType: 'blob' });
    }
}
