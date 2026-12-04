import { HttpClient, HttpContext } from "@angular/common/http";
import { inject, Injectable } from "@angular/core";
import { SKIP_ERROR_TOAST } from "@/core/http/http-context";
import {
    ICheckSubmission,
    ICheckSubmissionResult,
    IDeleteSubmission,
    IDeleteSubmissionResult,
    IExportSheetNamesQuery,
    IExportSheetSubmission,
    IExportSubmission,
    IFindPagingQaEntryUserStats,
    IFindPagingSubmission,
    IFindStats,
    IFindSubmissionDetail,
    IFindSubmissionFieldValue,
    IImportExcelOverwriteSubmission,
    IImportExcelSubmission,
    IImportFieldMapping,
    IImportRunning,
    IImportOverwriteSubmission,
    IImportSheetHeadersQuery,
    IImportSheetSubmission,
    ILatestWorkingSubmission,
    IListQaSubmission,
    IListSubmission,
    IMatchImportFieldMapping,
    IProgressDailyStats,
    IProgressUserStats,
    IQaEntryUserStats,
    IQaFieldStats,
    IQaStatsSummary,
    IQaSubmissionDetail,
    IReviewQaResult,
    IReviewQaSubmission,
    ISaveImportFieldMapping,
    ISubmissionCount,
    ISubmissionDetail,
    ISubmissionExportJob,
    ISubmissionExportSheetJob,
    ISubmissionFieldValue,
    ISubmissionFilter,
    ISubmissionImportJob,
    ISubmissionQaLog,
    ISubmissionTimeline,
    IUploadImportExcelResult,
    IVerifyImportResultMap,
} from "@/models/submission.model";
import { ISheetHeader } from "@/models/document-field.model";
import { ImportKind, LatestWorkingType } from "@/shared/constants/submission.constants";
import { IBaseResponsePaging, IBaseResponseWithData } from "@/shared/models/request-paging.base.models";
import { apiUrl } from "@/shared/utils/api-url";

@Injectable({
  providedIn: 'root'
})
export class SubmissionService {
    api = apiUrl('construction/submission');
    http = inject(HttpClient);

    paging(query: IFindPagingSubmission) {
        return this.http.get<IBaseResponsePaging<IListSubmission>>(`${this.api}/paging`, { params: this.toParams(query) });
    }

    count(query: ISubmissionFilter) {
        return this.http.get<IBaseResponseWithData<ISubmissionCount>>(`${this.api}/count`, { params: this.toParams(query) });
    }

    qaPaging(query: IFindPagingSubmission) {
        return this.http.get<IBaseResponsePaging<IListQaSubmission>>(`${this.api}/qa/paging`, { params: this.toParams(query) });
    }

    fieldValues(query: IFindSubmissionFieldValue) {
        return this.http.get<IBaseResponseWithData<ISubmissionFieldValue[]>>(`${this.api}/field-values`, { params: this.toParams(query) });
    }

    latestWorking(projectId: number, documentTypeId: number, type: LatestWorkingType) {
        return this.http.get<IBaseResponseWithData<ILatestWorkingSubmission | null>>(`${this.api}/latest-working`, { params: { projectId, documentTypeId, type } });
    }

    // Link tải bản ký của văn bản (sống vài phút)
    getSignedUrl(id: number) {
        return this.http.get<IBaseResponseWithData<string>>(`${this.api}/${id}/signed-url`);
    }

    findById(id: number, query: IFindSubmissionDetail) {
        return this.http.get<IBaseResponseWithData<ISubmissionDetail>>(`${this.api}/${id}`, { params: this.toParams(query) });
    }

    // Văn bản kế / trước trong bộ lọc; hết văn bản → 317
    next(id: number, query: ISubmissionFilter) {
        return this.http.get<IBaseResponseWithData<ISubmissionDetail>>(`${this.api}/${id}/next`, { params: this.toParams(query) });
    }

    previous(id: number, query: ISubmissionFilter) {
        return this.http.get<IBaseResponseWithData<ISubmissionDetail>>(`${this.api}/${id}/previous`, { params: this.toParams(query) });
    }

    check(body: ICheckSubmission) {
        return this.http.put<IBaseResponseWithData<ICheckSubmissionResult>>(`${this.api}/check`, body);
    }

    // Tất cả hoặc không: một Id sai là không xoá Id nào
    delete(body: IDeleteSubmission) {
        return this.http.delete<IBaseResponseWithData<IDeleteSubmissionResult>>(this.api, { body });
    }

    findQaById(id: number, query: IFindSubmissionDetail) {
        return this.http.get<IBaseResponseWithData<IQaSubmissionDetail>>(`${this.api}/${id}/qa`, { params: this.toParams(query) });
    }

    // pageSize = -1: lấy hết lượt QA của văn bản
    qaLogs(id: number) {
        return this.http.get<IBaseResponsePaging<ISubmissionQaLog>>(`${this.api}/${id}/qa-logs`, { params: { pageNumber: 1, pageSize: -1 } });
    }

    reviewQa(body: IReviewQaSubmission) {
        return this.http.put<IBaseResponseWithData<IReviewQaResult>>(`${this.api}/qa`, body);
    }

    timeline(id: number) {
        return this.http.get<IBaseResponseWithData<ISubmissionTimeline[]>>(`${this.api}/${id}/timeline`);
    }

    // Tải bằng DownloadService: thành công là PDF, lỗi là JSON IBaseResponse (HTTP 200)
    proxyFileUrl(fileUrl: string) {
        return `${this.api}/proxy-file?url=${encodeURIComponent(fileUrl)}`;
    }

    progressDailyStats(query: IFindStats) {
        return this.http.get<IBaseResponseWithData<IProgressDailyStats>>(`${this.api}/progress-stats/daily`, { params: this.toParams(query) });
    }

    // Năng suất theo người nhập / chấm trong khoảng ngày, không phụ thuộc QA (Task 70)
    findProgressUserStats(filter: IFindStats) {
        return this.http.get<IBaseResponseWithData<IProgressUserStats>>(`${this.api}/progress-stats/users`, { params: this.toParams(filter) });
    }

    qaStatsSummary(query: IFindStats) {
        return this.http.get<IBaseResponseWithData<IQaStatsSummary>>(`${this.api}/qa-stats/summary`, { params: this.toParams(query) });
    }

    qaStatsFields(query: IFindStats) {
        return this.http.get<IBaseResponseWithData<IQaFieldStats[]>>(`${this.api}/qa-stats/fields`, { params: this.toParams(query) });
    }

    // skipErrorToast: khối chỉ dùng số này làm phần phụ nên lỗi HTTP không toast (Báo cáo tiến độ, cột chất lượng của Năng suất)
    qaStatsEntryUsers(query: IFindPagingQaEntryUserStats, skipErrorToast = false) {
        return this.http.get<IBaseResponsePaging<IQaEntryUserStats>>(`${this.api}/qa-stats/entry-users`, {
            params: this.toParams(query),
            context: new HttpContext().set(SKIP_ERROR_TOAST, skipErrorToast),
        });
    }

    // Chạy thử import từ link Google Sheet gửi lên, không ghi DB
    verifyImport<K extends ImportKind>(kind: K, body: IImportSheetSubmission | IImportOverwriteSubmission) {
        return this.http.post<IBaseResponseWithData<IVerifyImportResultMap[K]>>(`${this.api}/import/${kind}/verify`, body);
    }

    // Đưa import Google Sheet vào hàng chờ chạy nền, trả jobId (= id tác vụ nền)
    createImportJob(kind: ImportKind, body: IImportSheetSubmission | IImportOverwriteSubmission) {
        return this.http.post<IBaseResponseWithData<ISubmissionImportJob>>(`${this.api}/import/${kind}/job`, body);
    }

    // Tên sheet + header dòng 1 của link Google Sheet; Admin / Leader của dự án, thay document-field/sheet-header
    getImportSheetHeaders(query: IImportSheetHeadersQuery) {
        return this.http.get<IBaseResponseWithData<ISheetHeader[]>>(`${this.api}/import/sheet-headers`, { params: this.toParams(query) });
    }

    // Gợi ý cột sheet cho từng trường theo tên cột đang lưu, không ghi DB
    matchImportFieldMapping(body: IMatchImportFieldMapping) {
        return this.http.post<IBaseResponseWithData<IImportFieldMapping[]>>(`${this.api}/import/field-mapping/match`, body);
    }

    // Lưu cột đã ghép của MỌI trường cho dự án + loại văn bản
    saveImportFieldMapping(body: ISaveImportFieldMapping) {
        return this.http.put<IBaseResponseWithData<IImportFieldMapping[]>>(`${this.api}/import/field-mapping`, body);
    }

    // observe 'events' + reportProgress để hiện % đang tải lên
    uploadImportExcel(file: File) {
        const formData = new FormData();
        formData.append('file', file);
        return this.http.post<IBaseResponseWithData<IUploadImportExcelResult>>(`${this.api}/import/excel/upload`, formData, {
            reportProgress: true,
            observe: 'events',
        });
    }

    verifyImportExcel<K extends ImportKind>(kind: K, body: IImportExcelSubmission | IImportExcelOverwriteSubmission) {
        return this.http.post<IBaseResponseWithData<IVerifyImportResultMap[K]>>(`${this.api}/import/excel/${kind}/verify`, body);
    }

    // Đưa import Excel vào hàng chờ chạy nền, trả jobId để hỏi trạng thái
    createImportExcelJob(kind: ImportKind, body: IImportExcelSubmission | IImportExcelOverwriteSubmission) {
        return this.http.post<IBaseResponseWithData<ISubmissionImportJob>>(`${this.api}/import/excel/${kind}`, body);
    }

    // Trạng thái tác vụ import Google / Excel, kèm câu kết quả hoặc câu lỗi khi xong
    findImportJob(jobId: string) {
        return this.http.get<IBaseResponseWithData<ISubmissionImportJob>>(`${this.api}/import/job/${jobId}`);
    }

    // Cặp có đang import nền không; hỏi ngầm khi vào màn / nối lại nên không toast lỗi mạng
    findImportRunning(projectId: number, documentTypeId: number) {
        return this.http.get<IBaseResponseWithData<IImportRunning>>(`${this.api}/import/running`, {
            params: { projectId, documentTypeId },
            context: new HttpContext().set(SKIP_ERROR_TOAST, true),
        });
    }

    // BE đọc bộ lọc + columns từ query (FromQuery), không có body
    createExportJob(query: IExportSubmission) {
        return this.http.post<IBaseResponseWithData<ISubmissionExportJob>>(`${this.api}/export-excel/job`, null, { params: this.toParams(query) });
    }

    // Gọi lại khi link tải hết hạn (15 phút) để lấy downloadUrl mới
    findExportJob(jobId: string) {
        return this.http.get<IBaseResponseWithData<ISubmissionExportJob>>(`${this.api}/export-excel/job/${jobId}`);
    }

    // Tên các tab của Google Sheet sẽ xuất vào, BE đọc bằng tài khoản Gmail đã kết nối
    getExportSheetNames(query: IExportSheetNamesQuery) {
        return this.http.get<IBaseResponseWithData<string[]>>(`${this.api}/export-sheet/sheet-names`, { params: this.toParams(query) });
    }

    // Như createExportJob, thêm url / sheetName / startRow; bộ lọc + columns đọc từ query, không có body
    createExportSheetJob(query: IExportSheetSubmission) {
        return this.http.post<IBaseResponseWithData<ISubmissionExportSheetJob>>(`${this.api}/export-sheet/job`, null, { params: this.toParams(query) });
    }

    findExportSheetJob(jobId: string) {
        return this.http.get<IBaseResponseWithData<ISubmissionExportSheetJob>>(`${this.api}/export-sheet/job/${jobId}`);
    }

    // Bỏ tham số trống nhưng giữ số 0: statusCheck = 0 / statusQa = 0 là lọc thật; mảng giữ nguyên để gửi lặp
    private toParams(query: ISubmissionFilter | IFindStats | IExportSubmission | IExportSheetNamesQuery | IImportSheetHeadersQuery) {
        return Object.fromEntries(Object.entries(query).filter(([, value]) => value !== undefined && value !== null && value !== ''));
    }
}
