import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IBaseResponse, IBaseResponseWithData } from '@app/ui';
import { IHolidaySetting, ISaveHoliday, ISaveHolidayRule, IViewHolidayRule, IViewHolidayYear } from '@/models/holiday.model';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class HolidayService {
    api = apiUrl('category/holiday');
    http = inject(HttpClient);

    findYear(year: number) {
        return this.http.get<IBaseResponseWithData<IViewHolidayYear>>(`${this.api}/year/${year}`);
    }

    generate(year: number) {
        return this.http.post<IBaseResponse>(`${this.api}/year/${year}/generate`, {});
    }

    confirm(year: number) {
        return this.http.post<IBaseResponse>(`${this.api}/year/${year}/confirm`, {});
    }

    create(body: ISaveHoliday) {
        return this.http.post<IBaseResponse>(this.api, body);
    }

    update(id: number, body: ISaveHoliday) {
        return this.http.put<IBaseResponse>(`${this.api}/${id}`, body);
    }

    delete(id: number) {
        return this.http.delete<IBaseResponse>(`${this.api}/${id}`);
    }

    findRules() {
        return this.http.get<IBaseResponseWithData<IViewHolidayRule[]>>(`${this.api}/rules`);
    }

    createRule(body: ISaveHolidayRule) {
        return this.http.post<IBaseResponse>(`${this.api}/rules`, body);
    }

    updateRule(id: number, body: ISaveHolidayRule) {
        return this.http.put<IBaseResponse>(`${this.api}/rules/${id}`, body);
    }

    findSettings() {
        return this.http.get<IBaseResponseWithData<IHolidaySetting>>(`${this.api}/settings`);
    }

    updateSettings(body: IHolidaySetting) {
        return this.http.put<IBaseResponse>(`${this.api}/settings`, body);
    }
}
