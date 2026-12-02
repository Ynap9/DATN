import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IDiagnostic, IVerifySignatureResult } from '@/models/signature-tool.model';
import { IBaseResponseWithData } from '@/shared/models/request-paging.base.models';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class SignatureToolService {
    api = apiUrl('digital-signature');
    http = inject(HttpClient);

    // Máy chủ chỉ đọc file từ luồng tải lên, không lưu lại
    verify(file: File) {
        const formData = new FormData();
        formData.append('File', file);
        return this.http.post<IBaseResponseWithData<IVerifySignatureResult>>(`${this.api}/verify`, formData);
    }

    diagnose() {
        return this.http.get<IBaseResponseWithData<IDiagnostic>>(`${this.api}/diagnostics`);
    }
}
