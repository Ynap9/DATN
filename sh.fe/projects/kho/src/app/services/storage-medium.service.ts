import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IBaseResponse, IBaseResponsePaging, IBaseResponseWithData } from '@app/ui';
import { IChangeStorageMediumStatus, IFindPagingStorageMedium, ISaveStorageMedium, IStorageMedium, IStorageMediumDetail, IStorageMediumOption } from '@/models/storage-medium.model';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({ providedIn: 'root' })
export class StorageMediumService {
    api = apiUrl('archive/storage-medium');
    http = inject(HttpClient);

    findPaging(query: IFindPagingStorageMedium) {
        return this.http.get<IBaseResponsePaging<IStorageMedium>>(this.api, { params: { ...query } });
    }

    findById(id: number) {
        return this.http.get<IBaseResponseWithData<IStorageMediumDetail>>(`${this.api}/${id}`);
    }

    findInUseOptions() {
        return this.http.get<IBaseResponseWithData<IStorageMediumOption[]>>(`${this.api}/in-use`);
    }

    create(body: ISaveStorageMedium) {
        return this.http.post<IBaseResponseWithData<number>>(this.api, body);
    }

    update(id: number, body: ISaveStorageMedium) {
        return this.http.put<IBaseResponse>(`${this.api}/${id}`, body);
    }

    changeStatus(id: number, body: IChangeStorageMediumStatus) {
        return this.http.put<IBaseResponse>(`${this.api}/${id}/status`, body);
    }

    delete(id: number) {
        return this.http.delete<IBaseResponse>(`${this.api}/${id}`);
    }
}
