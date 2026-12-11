import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IBackgroundTask, IBackgroundTaskDetail, IFindPagingBackgroundTask } from '@/models/background-task.model';
import { IBaseResponsePaging, IBaseResponseWithData } from '@/shared/models/request-paging.base.models';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class BackgroundTaskService {
    api = apiUrl('core/background-task');
    http = inject(HttpClient);

    findPaging(query: IFindPagingBackgroundTask) {
        return this.http.get<IBaseResponsePaging<IBackgroundTask>>(`${this.api}/paging`, { params: { ...query } });
    }

    findById(id: number) {
        return this.http.get<IBaseResponseWithData<IBackgroundTaskDetail>>(`${this.api}/${id}`);
    }
}
