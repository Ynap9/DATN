import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IBaseResponsePaging } from '@app/ui';
import { IFindPagingTracking, ITracking } from '@/models/tracking.model';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class TrackingService {
    api = apiUrl('usage/tracking');
    http = inject(HttpClient);

    findPaging(query: IFindPagingTracking) {
        return this.http.get<IBaseResponsePaging<ITracking>>(this.api, { params: { ...query } });
    }
}
