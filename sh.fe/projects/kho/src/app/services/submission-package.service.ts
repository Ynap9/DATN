import { HttpClient, HttpContext } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IBaseResponse, IBaseResponseWithData } from '@app/ui';
import { SKIP_ERROR_TOAST } from '@/core/http/http-context';
import { IPackageRange, ISubmissionAttachments, ISubmissionPackages, IUploadPackageResult } from '@/models/submission-package.model';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({ providedIn: 'root' })
export class SubmissionPackageService {
    api = apiUrl('submission/package');
    http = inject(HttpClient);

    // observe 'events' để hiện % tải lên; requestId giữ nguyên khi bấm lại để BE trả lượt cũ.
    // Khoảng từ – đến gửi đủ chỉ số (ô trống gửi chuỗi rỗng) vì BE đọc danh sách theo chỉ số liền
    upload(registrationId: number, files: File[], ranges: IPackageRange[], requestId: string) {
        const formData = new FormData();
        formData.append('RequestId', requestId);
        files.forEach((file, index) => {
            formData.append('Files', file);
            formData.append(`Ranges[${index}].FromNo`, ranges[index]?.fromNo?.toString() ?? '');
            formData.append(`Ranges[${index}].ToNo`, ranges[index]?.toNo?.toString() ?? '');
        });
        return this.http.post<IBaseResponseWithData<IUploadPackageResult>>(`${this.api}/${registrationId}`, formData, {
            reportProgress: true,
            observe: 'events',
            context: new HttpContext().set(SKIP_ERROR_TOAST, true),
        });
    }

    findPackages(registrationId: number) {
        return this.http.get<IBaseResponseWithData<ISubmissionPackages>>(`${this.api}/${registrationId}`);
    }

    deletePackage(id: number) {
        return this.http.delete<IBaseResponse>(`${this.api}/${id}`);
    }

    uploadAttachments(registrationId: number, kind: number, files: File[]) {
        const formData = new FormData();
        formData.append('Kind', String(kind));
        files.forEach((file) => formData.append('Files', file));
        return this.http.post<IBaseResponse>(`${this.api}/${registrationId}/attachments`, formData);
    }

    findAttachments(registrationId: number) {
        return this.http.get<IBaseResponseWithData<ISubmissionAttachments>>(`${this.api}/${registrationId}/attachments`);
    }

    findAttachmentUrl(id: number) {
        return this.http.get<IBaseResponseWithData<string>>(`${this.api}/attachment/${id}/url`);
    }

    deleteAttachment(id: number) {
        return this.http.delete<IBaseResponse>(`${this.api}/attachment/${id}`);
    }
}
