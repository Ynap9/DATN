import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IAiOcrResult, IRunProjectAiOcr, IViewRunProjectAiOcr } from '@/models/ai-ocr.model';
import { IBaseResponseWithData } from '@/shared/models/request-paging.base.models';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class AiOcrService {
    api = apiUrl('ai/ocr');
    http = inject(HttpClient);

    // Đọc thử một văn bản theo cấu hình đã lưu, không ghi vào văn bản
    preview(submissionId: number) {
        return this.http.post<IBaseResponseWithData<IAiOcrResult>>(`${this.api}/submission/${submissionId}/preview`, {});
    }

    // OCR cả dự án và ghi vào dữ liệu văn bản (tác vụ nền); editedMode null mà dự án có văn bản đã sửa thì BE trả số liệu để hỏi
    runProject(projectId: number, body: IRunProjectAiOcr) {
        return this.http.post<IBaseResponseWithData<IViewRunProjectAiOcr>>(`${this.api}/project/${projectId}/run`, body);
    }
}
