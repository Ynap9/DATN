import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IBackgroundTaskDetail } from '@/models/background-task.model';
import { IBaseResponseWithData } from '@/shared/models/request-paging.base.models';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class BackgroundTaskService {
    api = apiUrl('core/background-task');
    http = inject(HttpClient);

    findById(id: number) {
        return this.http.get<IBaseResponseWithData<IBackgroundTaskDetail>>(`${this.api}/${id}`);
    }
}
