import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IBaseResponse, IBaseResponseWithData } from '@app/ui';
import { IFindBusinessRule, IViewBusinessRule } from '@/models/business-rule.model';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class BusinessRuleService {
    api = apiUrl('category/business-rule');
    http = inject(HttpClient);

    find(query: IFindBusinessRule) {
        return this.http.get<IBaseResponseWithData<IViewBusinessRule[]>>(this.api, { params: { ...query } });
    }

    updateValue(id: number, value: number | null) {
        return this.http.put<IBaseResponse>(`${this.api}/${id}/value`, { value });
    }
}
