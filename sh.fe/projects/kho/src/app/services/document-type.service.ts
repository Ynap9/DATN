import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IBaseRequestPaging, IBaseResponse, IBaseResponsePaging, IBaseResponseWithData } from '@app/ui';
import { ISaveInternalField, IUpdateDocumentField, IViewDocumentTypeDetail, IViewDocumentTypeListItem } from '@/models/document-type.model';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class DocumentTypeService {
    api = apiUrl('category/document-type');
    http = inject(HttpClient);

    findPaging(query: IBaseRequestPaging) {
        return this.http.get<IBaseResponsePaging<IViewDocumentTypeListItem>>(`${this.api}/paging`, { params: { ...query } });
    }

    findById(id: number) {
        return this.http.get<IBaseResponseWithData<IViewDocumentTypeDetail>>(`${this.api}/${id}`);
    }

    // Lưu cả bảng trường một lần: tên hiển thị, 3 cờ, thứ tự
    updateFields(id: number, body: IUpdateDocumentField[]) {
        return this.http.put<IBaseResponse>(`${this.api}/${id}/fields`, body);
    }

    createInternalField(id: number, body: ISaveInternalField) {
        return this.http.post<IBaseResponse>(`${this.api}/${id}/internal-fields`, body);
    }

    updateInternalField(fieldId: number, body: ISaveInternalField) {
        return this.http.put<IBaseResponse>(`${this.api}/internal-fields/${fieldId}`, body);
    }

    deleteInternalField(fieldId: number) {
        return this.http.delete<IBaseResponse>(`${this.api}/internal-fields/${fieldId}`);
    }

    copyFrom(id: number, sourceId: number) {
        return this.http.post<IBaseResponse>(`${this.api}/${id}/copy-from/${sourceId}`, {});
    }
}
