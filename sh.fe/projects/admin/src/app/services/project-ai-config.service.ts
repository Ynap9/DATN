import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { ISaveProjectAiConfig, IViewProjectAiConfig } from '@/models/project-ai-config.model';
import { IBaseResponse, IBaseResponseWithData } from '@/shared/models/request-paging.base.models';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class ProjectAiConfigService {
    api = apiUrl('ai/project-config');
    http = inject(HttpClient);

    // Cặp chưa cấu hình thì data = null
    findByPair(projectId: number, documentTypeId: number) {
        return this.http.get<IBaseResponseWithData<IViewProjectAiConfig | null>>(this.pairUrl(projectId, documentTypeId));
    }

    save(projectId: number, documentTypeId: number, body: ISaveProjectAiConfig) {
        return this.http.put<IBaseResponseWithData<number>>(this.pairUrl(projectId, documentTypeId), body);
    }

    remove(projectId: number, documentTypeId: number) {
        return this.http.delete<IBaseResponse>(this.pairUrl(projectId, documentTypeId));
    }

    private pairUrl(projectId: number, documentTypeId: number) {
        return `${this.api}/project/${projectId}/document-type/${documentTypeId}`;
    }
}
