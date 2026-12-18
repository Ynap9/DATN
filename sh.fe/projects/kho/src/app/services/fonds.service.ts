import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IBaseResponse, IBaseResponsePaging, IBaseResponseWithData } from '@app/ui';
import {
    ICloseFonds,
    IFindPagingFonds,
    ISaveFonds,
    IViewFondsAccession,
    IViewFondsDetail,
    IViewFondsGroup,
    IViewFondsLanguage,
    IViewFondsListItem,
} from '@/models/fonds.model';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class FondsService {
    api = apiUrl('archive/fonds');
    importApi = apiUrl('archive/import');
    http = inject(HttpClient);

    findPaging(query: IFindPagingFonds) {
        return this.http.get<IBaseResponsePaging<IViewFondsListItem>>(`${this.api}/paging`, { params: { ...query } });
    }

    findById(id: number) {
        return this.http.get<IBaseResponseWithData<IViewFondsDetail>>(`${this.api}/${id}`);
    }

    findLanguages() {
        return this.http.get<IBaseResponseWithData<IViewFondsLanguage[]>>(`${this.api}/languages`);
    }

    create(body: ISaveFonds) {
        return this.http.post<IBaseResponseWithData<number>>(this.api, body);
    }

    update(id: number, body: ISaveFonds) {
        return this.http.put<IBaseResponse>(`${this.api}/${id}`, body);
    }

    close(id: number, body: ICloseFonds) {
        return this.http.post<IBaseResponse>(`${this.api}/${id}/close`, body);
    }

    updateClassificationType(id: number, classificationType: number) {
        return this.http.put<IBaseResponse>(`${this.api}/${id}/classification-type`, { classificationType });
    }

    findGroups(id: number) {
        return this.http.get<IBaseResponseWithData<IViewFondsGroup[]>>(`${this.api}/${id}/groups`);
    }

    createGroup(id: number, parentId: number | null, name: string) {
        return this.http.post<IBaseResponse>(`${this.api}/${id}/groups`, { parentId, name });
    }

    updateGroup(groupId: number, name: string) {
        return this.http.put<IBaseResponse>(`${this.api}/groups/${groupId}`, { name });
    }

    deleteGroup(groupId: number) {
        return this.http.delete<IBaseResponse>(`${this.api}/groups/${groupId}`);
    }

    moveGroup(groupId: number, direction: number) {
        return this.http.post<IBaseResponse>(`${this.api}/groups/${groupId}/move`, { direction });
    }

    // Các lần nộp vào phông (API của module nạp gói)
    findAccessions(id: number) {
        return this.http.get<IBaseResponseWithData<IViewFondsAccession[]>>(`${this.importApi}/by-fonds/${id}`);
    }
}
