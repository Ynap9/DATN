import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IFindPagingPreservationEvent, IPreservationEvent } from '@/models/preservation-event.model';
import { IBaseResponsePaging } from '@app/ui';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class PreservationEventService {
    api = apiUrl('archive/event');
    http = inject(HttpClient);

    findByDossier(query: IFindPagingPreservationEvent) {
        return this.http.get<IBaseResponsePaging<IPreservationEvent>>(`${this.api}/paging`, { params: { ...query } });
    }
}
