import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { ISaveTopic, ITopic, ITopicDetail, ITopicDossier, IUpdateTopicPublic } from '@/models/topic.model';
import { IBaseRequestPaging, IBaseResponse, IBaseResponsePaging, IBaseResponseWithData } from '@app/ui';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class TopicService {
    api = apiUrl('archive/topic');
    http = inject(HttpClient);

    findAll(keyword = '') {
        return this.http.get<IBaseResponseWithData<ITopic[]>>(this.api, { params: keyword ? { keyword } : {} });
    }

    findById(id: number) {
        return this.http.get<IBaseResponseWithData<ITopicDetail>>(`${this.api}/${id}`);
    }

    create(body: ISaveTopic) {
        return this.http.post<IBaseResponseWithData<number>>(this.api, body);
    }

    update(id: number, body: ISaveTopic) {
        return this.http.put<IBaseResponse>(`${this.api}/${id}`, body);
    }

    delete(id: number) {
        return this.http.delete<IBaseResponse>(`${this.api}/${id}`);
    }

    findDossiers(id: number, query: IBaseRequestPaging) {
        return this.http.get<IBaseResponsePaging<ITopicDossier>>(`${this.api}/${id}/dossiers`, { params: { ...query } });
    }

    updatePublic(id: number, body: IUpdateTopicPublic) {
        return this.http.put<IBaseResponse>(`${this.api}/${id}/public`, body);
    }

    addDossiers(id: number, dossierIds: number[]) {
        return this.http.post<IBaseResponse>(`${this.api}/${id}/dossiers`, { dossierIds });
    }

    removeDossier(id: number, dossierId: number) {
        return this.http.delete<IBaseResponse>(`${this.api}/${id}/dossiers/${dossierId}`);
    }

    findTopicsOfDossier(dossierId: number) {
        return this.http.get<IBaseResponseWithData<number[]>>(`${this.api}/dossier/${dossierId}`);
    }

    setTopicsOfDossier(dossierId: number, topicIds: number[]) {
        return this.http.put<IBaseResponse>(`${this.api}/dossier/${dossierId}`, { topicIds });
    }
}
