import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IBaseResponseWithData } from '@app/ui';
import { IAccessionSigningSummary, ICreateAccessionSigningBatch, ICreateAccessionSigningBatchResult } from '@/models/system-signing.model';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class SystemSigningService {
    api = apiUrl('digital-signature/system-signing');
    http = inject(HttpClient);

    findAccessionSummary(accessionId: number) {
        return this.http.get<IBaseResponseWithData<IAccessionSigningSummary>>(`${this.api}/accession/${accessionId}/summary`);
    }

    // Tạo lô ký rồi kiểm từng tệp ở nền: tệp đã có chữ ký giữ nguyên, tệp chưa ký đưa vào lô
    createForAccession(body: ICreateAccessionSigningBatch) {
        return this.http.post<IBaseResponseWithData<ICreateAccessionSigningBatchResult>>(`${this.api}/accession`, body);
    }
}
