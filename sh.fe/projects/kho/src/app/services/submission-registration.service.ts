import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IBaseResponse, IBaseResponsePaging, IBaseResponseWithData } from '@app/ui';
import { DownloadService } from '@/core/http/download.service';
import {
    IAgreeRegistration,
    ICatalogItem,
    IFindPagingRegistration,
    IHandover,
    IRegistrationAgency,
    IRegistrationAgencyOption,
    IRegistrationDetail,
    IRegistrationFonds,
    IRejectRegistration,
    ISaveHandover,
    ISaveRegistration,
    ISubmitRegistrationResult,
    IViewRegistration,
} from '@/models/submission-registration.model';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({ providedIn: 'root' })
export class SubmissionRegistrationService {
    api = apiUrl('submission/registration');
    http = inject(HttpClient);
    private readonly _downloadService = inject(DownloadService);

    findPaging(query: IFindPagingRegistration) {
        return this.http.get<IBaseResponsePaging<IViewRegistration>>(`${this.api}/paging`, { params: { ...query } });
    }

    findById(id: number) {
        return this.http.get<IBaseResponseWithData<IRegistrationDetail>>(`${this.api}/${id}`);
    }

    create(body: ISaveRegistration) {
        return this.http.post<IBaseResponseWithData<number>>(this.api, body);
    }

    update(id: number, body: ISaveRegistration) {
        return this.http.put<IBaseResponse>(this.api, { id, ...body });
    }

    delete(id: number) {
        return this.http.delete<IBaseResponse>(`${this.api}/${id}`);
    }

    replaceCatalog(id: number, items: ICatalogItem[]) {
        return this.http.put<IBaseResponse>(`${this.api}/${id}/catalog`, items);
    }

    importCatalog(id: number, file: File) {
        const formData = new FormData();
        formData.append('File', file);
        return this.http.post<IBaseResponseWithData<number>>(`${this.api}/${id}/catalog/import`, formData);
    }

    uploadRequestLetter(id: number, file: File) {
        const formData = new FormData();
        formData.append('File', file);
        return this.http.post<IBaseResponse>(`${this.api}/${id}/request-letter`, formData);
    }

    // Lỗi nghiệp vụ BE trả JSON thay cho tệp
    exportCatalog(id: number) {
        return this._downloadService.get(`${this.api}/${id}/catalog/export`);
    }

    findHandover(id: number) {
        return this.http.get<IBaseResponseWithData<IHandover>>(`${this.api}/${id}/handover`);
    }

    saveHandover(id: number, body: ISaveHandover) {
        return this.http.put<IBaseResponse>(`${this.api}/${id}/handover`, body);
    }

    // DOCX dựng lại mỗi lần tải; lỗi nghiệp vụ BE trả JSON thay cho tệp
    exportHandoverReport(id: number) {
        return this._downloadService.get(`${this.api}/${id}/handover/report`);
    }

    exportCatalogTemplate(catalogType: number) {
        return this._downloadService.get(`${this.api}/catalog-template/${catalogType}`);
    }

    submit(id: number) {
        return this.http.post<IBaseResponseWithData<ISubmitRegistrationResult>>(`${this.api}/${id}/submit`, {});
    }

    commentCatalogItem(itemId: number, comment: string | null) {
        return this.http.put<IBaseResponse>(`${this.api}/catalog-item/${itemId}/comment`, { comment });
    }

    return(id: number, note: string | null) {
        return this.http.post<IBaseResponse>(`${this.api}/${id}/return`, { note });
    }

    agree(id: number, body: IAgreeRegistration) {
        return this.http.post<IBaseResponse>(`${this.api}/${id}/agree`, body);
    }

    reject(id: number, body: IRejectRegistration) {
        return this.http.post<IBaseResponse>(`${this.api}/${id}/reject`, body);
    }

    findFonds() {
        return this.http.get<IBaseResponseWithData<IRegistrationFonds[]>>(`${this.api}/fonds`);
    }

    findReviewFonds(id: number) {
        return this.http.get<IBaseResponseWithData<IRegistrationFonds[]>>(`${this.api}/${id}/review-fonds`);
    }

    findCurrentAgency() {
        return this.http.get<IBaseResponseWithData<IRegistrationAgency | null>>(`${this.api}/current-agency`);
    }

    findAgencies() {
        return this.http.get<IBaseResponseWithData<IRegistrationAgencyOption[]>>(`${this.api}/agencies`);
    }
}
