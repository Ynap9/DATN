import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { ISaveProjectAiBudget, IViewProjectAiBudget } from '@/models/project-ai-budget.model';
import { IBaseResponse, IBaseResponseWithData } from '@/shared/models/request-paging.base.models';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class ProjectAiBudgetService {
    api = apiUrl('ai/project-budget');
    http = inject(HttpClient);

    findByProject(projectId: number) {
        return this.http.get<IBaseResponseWithData<IViewProjectAiBudget>>(`${this.api}/${projectId}`);
    }

    save(projectId: number, body: ISaveProjectAiBudget) {
        return this.http.put<IBaseResponse>(`${this.api}/${projectId}`, body);
    }
}
