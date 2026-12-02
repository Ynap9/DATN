import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IViewPluginSetup, IViewPluginVersion } from '@/models/plugin.model';
import { IBaseResponseWithData } from '@/shared/models/request-paging.base.models';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class PluginService {
    api = apiUrl('digital-signature/plugin');
    http = inject(HttpClient);

    // Máy chủ đối chiếu phiên bản plugin với danh sách hỗ trợ
    getVersion(version: string) {
        return this.http.get<IBaseResponseWithData<IViewPluginVersion>>(`${this.api}/version`, { params: { version } });
    }

    getSetup() {
        return this.http.get<IBaseResponseWithData<IViewPluginSetup>>(`${this.api}/setup`);
    }

    // Bộ cài là file nhị phân, tải bằng DownloadService; lỗi nghiệp vụ vẫn là JSON nằm trong blob
    setupContentUrl() {
        return `${this.api}/setup/content`;
    }
}
