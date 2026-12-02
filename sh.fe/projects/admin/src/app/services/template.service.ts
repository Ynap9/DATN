import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import {
    ICreateTemplate,
    IFindPagingTemplate,
    IUpdateConfigTemplate,
    IUpdateTemplate,
    IViewTemplate,
    IViewTemplateDetail,
} from '@/models/template.model';
import { IBaseResponse, IBaseResponsePaging, IBaseResponseWithData } from '@/shared/models/request-paging.base.models';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class TemplateService {
    api = apiUrl('digital-signature/template');
    http = inject(HttpClient);

    findPaging(query: IFindPagingTemplate) {
        return this.http.get<IBaseResponsePaging<IViewTemplate>>(`${this.api}/paging`, { params: { ...query } });
    }

    findById(id: number) {
        return this.http.get<IBaseResponseWithData<IViewTemplateDetail>>(`${this.api}/${id}`);
    }

    // PDF mẫu để thử đặt khối, tải bằng DownloadService; lỗi nghiệp vụ vẫn là JSON nằm trong blob
    sampleFileUrl() {
        return `${this.api}/sample-file`;
    }

    create(body: ICreateTemplate) {
        return this.http.post<IBaseResponseWithData<IViewTemplateDetail>>(this.api, body);
    }

    update(id: number, body: IUpdateTemplate) {
        return this.http.put<IBaseResponse>(`${this.api}/${id}`, body);
    }

    // Ghi đè toàn bộ cấu hình; positions gửi kiểu positions[i].field
    updateConfig(id: number, config: IUpdateConfigTemplate) {
        const formData = new FormData();
        const { positions, stampImage, wetSignatureImage, ...fields } = config;
        Object.entries(fields).forEach(([key, value]) => {
            if (value !== null && value !== undefined) {
                formData.append(this.pascal(key), String(value));
            }
        });
        if (stampImage) {
            formData.append('StampImage', stampImage);
        }
        if (wetSignatureImage) {
            formData.append('WetSignatureImage', wetSignatureImage);
        }
        positions.forEach((position, index) => {
            Object.entries(position).forEach(([key, value]) => formData.append(`Positions[${index}].${this.pascal(key)}`, String(value)));
        });
        return this.http.put<IBaseResponseWithData<IViewTemplateDetail>>(`${this.api}/${id}/config`, formData);
    }

    delete(id: number) {
        return this.http.delete<IBaseResponse>(`${this.api}/${id}`);
    }

    private pascal(key: string) {
        return key.charAt(0).toUpperCase() + key.slice(1);
    }
}
