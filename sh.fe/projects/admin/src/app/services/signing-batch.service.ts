import { HttpClient, HttpContext } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { SKIP_ERROR_TOAST } from '@/core/http/http-context';
import {
    ICreateProjectSigningBatch,
    ICreateSigningBatch,
    IFindPagingSigningBatch,
    IListSigningBatch,
    IViewSigningBatchZipJob,
    IOpenSessionSigningBatch,
    ISignatureRequest,
    ISignatureResult,
    ISignableProject,
    ISigningBatchProgress,
    IViewSigningBatch,
    IViewSigningBatchFile,
} from '@/models/signing-batch.model';
import { IBaseResponse, IBaseResponsePaging, IBaseResponseWithData } from '@/shared/models/request-paging.base.models';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class SigningBatchService {
    api = apiUrl('digital-signature/signing-batch');
    http = inject(HttpClient);

    // Admin thấy mọi lô, người khác chỉ lô mình tạo
    findPaging(query: IFindPagingSigningBatch) {
        return this.http.get<IBaseResponsePaging<IListSigningBatch>>(`${this.api}/paging`, { params: { ...query } });
    }

    // Dự án đang nghiệm thu / đã xong mà người gọi được ký
    findSignableProjects() {
        return this.http.get<IBaseResponseWithData<ISignableProject[]>>(`${this.api}/project`);
    }

    createFromProject(body: ICreateProjectSigningBatch) {
        return this.http.post<IBaseResponseWithData<IViewSigningBatch>>(`${this.api}/project`, body);
    }

    findById(id: number) {
        return this.http.get<IBaseResponseWithData<IViewSigningBatch>>(`${this.api}/${id}`);
    }

    delete(id: number) {
        return this.http.delete<IBaseResponse>(`${this.api}/${id}`);
    }

    // Nén các file đã ký thành ZIP ở nền, hỏi tiến độ bằng findZipJob
    createZipJob(id: number) {
        return this.http.post<IBaseResponseWithData<IViewSigningBatchZipJob>>(`${this.api}/${id}/zip`, null);
    }

    findZipJob(jobId: string) {
        return this.http.get<IBaseResponseWithData<IViewSigningBatchZipJob>>(`${this.api}/zip/${jobId}`);
    }

    // Lô đang dở của người dùng (null khi không có), để màn ký tự mở lại
    findRunning() {
        return this.http.get<IBaseResponseWithData<IViewSigningBatch | null>>(`${this.api}/running`);
    }

    getFiles(id: number) {
        return this.http.get<IBaseResponseWithData<IViewSigningBatchFile[]>>(`${this.api}/${id}/files`);
    }

    create(body: ICreateSigningBatch) {
        return this.http.post<IBaseResponseWithData<IViewSigningBatch>>(this.api, body);
    }

    // Gửi tuần tự từng lượt (≤ 200 file): hai lượt song song sẽ trùng số thứ tự. Màn tự báo lỗi tải lên nên tắt toast HTTP
    addFiles(id: number, files: File[]) {
        const formData = new FormData();
        files.forEach((file) => formData.append('Files', file));
        return this.http.post<IBaseResponseWithData<IViewSigningBatch>>(`${this.api}/${id}/files`, formData, {
            context: new HttpContext().set(SKIP_ERROR_TOAST, true),
        });
    }

    removeFile(id: number, fileId: number) {
        return this.http.delete<IBaseResponseWithData<IViewSigningBatch>>(`${this.api}/${id}/files/${fileId}`);
    }

    openSession(id: number, body: IOpenSessionSigningBatch) {
        return this.http.post<IBaseResponseWithData<IViewSigningBatch>>(`${this.api}/${id}/session`, body, {
            context: new HttpContext().set(SKIP_ERROR_TOAST, true),
        });
    }

    // PDF nguồn của một file trong lô để xem trước khối chữ ký, tải bằng DownloadService; lỗi nghiệp vụ vẫn là JSON nằm trong blob
    sourceFileUrl(id: number, fileId: number) {
        return `${this.api}/${id}/files/${fileId}/source`;
    }

    // skipErrorToast: lời gọi dọn dẹp sau khi vòng ký đã gãy, lỗi (mất mạng, lô đã tự dừng) là điều chờ sẵn nên không hiện toast
    closeSession(id: number, skipErrorToast = false) {
        return this.http.delete<IBaseResponse>(`${this.api}/${id}/session`, { context: new HttpContext().set(SKIP_ERROR_TOAST, skipErrorToast) });
    }

    start(id: number) {
        return this.http.post<IBaseResponseWithData<IViewSigningBatch>>(`${this.api}/${id}/start`, null);
    }

    pause(id: number, skipErrorToast = false) {
        return this.http.post<IBaseResponseWithData<IViewSigningBatch>>(`${this.api}/${id}/pause`, null, { context: new HttpContext().set(SKIP_ERROR_TOAST, skipErrorToast) });
    }

    cancel(id: number) {
        return this.http.post<IBaseResponseWithData<IViewSigningBatch>>(`${this.api}/${id}/cancel`, null);
    }

    getProgress(id: number) {
        return this.http.get<IBaseResponseWithData<ISigningBatchProgress>>(`${this.api}/${id}/progress`, {
            context: new HttpContext().set(SKIP_ERROR_TOAST, true),
        });
    }

    // Long-poll tối đa 25 giây: trả mảng rỗng khi hết giờ chờ, gọi lại
    takeRequests(id: number) {
        return this.http.get<IBaseResponseWithData<ISignatureRequest[]>>(`${this.api}/${id}/requests`, {
            context: new HttpContext().set(SKIP_ERROR_TOAST, true),
        });
    }

    // Nộp chữ ký và nhận luôn đợt yêu cầu kế tiếp
    submitSignatures(id: number, results: ISignatureResult[]) {
        return this.http.post<IBaseResponseWithData<ISignatureRequest[]>>(`${this.api}/${id}/signatures`, results, {
            context: new HttpContext().set(SKIP_ERROR_TOAST, true),
        });
    }

    getSignedFileUrl(id: number, fileId: number) {
        return this.http.get<IBaseResponseWithData<string>>(`${this.api}/${id}/files/${fileId}/signed-url`);
    }
}
