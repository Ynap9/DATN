import { HttpClient, HttpContext } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { SKIP_ERROR_TOAST } from '@/core/http/http-context';
import {
    IBuildPackageSession,
    ICreatePackageSession,
    IFindPagingPackageDocument,
    IPackageBuild,
    IPackageBuildProgress,
    IPackageDocument,
    IPackageSessionProgress,
    IViewAddFilesPackageSession,
    IViewCreatePackageSession,
    IViewPackageSessionResult,
} from '@/models/package-session.model';
import { IBaseResponsePaging, IBaseResponseWithData } from '@/shared/models/request-paging.base.models';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({
    providedIn: 'root',
})
export class PackageSessionService {
    api = apiUrl('packaging/session');
    http = inject(HttpClient);

    create(body: ICreatePackageSession) {
        return this.http.post<IBaseResponseWithData<IViewCreatePackageSession>>(this.api, body);
    }

    // Files và RelativePaths cùng thứ tự; observe 'events' + reportProgress để hiện tiến độ theo byte.
    // Tắt toast lỗi HTTP vì màn tự hiện "Tải lên lỗi ở lô k" kèm nút thử lại
    addFiles(id: number, files: File[], relativePaths: string[]) {
        const formData = new FormData();
        files.forEach((file, index) => {
            formData.append('Files', file);
            formData.append('RelativePaths', relativePaths[index]);
        });
        return this.http.post<IBaseResponseWithData<IViewAddFilesPackageSession>>(`${this.api}/${id}/files`, formData, {
            reportProgress: true,
            observe: 'events',
            context: new HttpContext().set(SKIP_ERROR_TOAST, true),
        });
    }

    start(id: number) {
        return this.http.post<IBaseResponseWithData<IPackageSessionProgress>>(`${this.api}/${id}/start`, null);
    }

    getProgress(id: number) {
        return this.http.get<IBaseResponseWithData<IPackageSessionProgress>>(`${this.api}/${id}/progress`);
    }

    getResult(id: number) {
        return this.http.get<IBaseResponseWithData<IViewPackageSessionResult>>(`${this.api}/${id}/result`);
    }

    findDocumentPaging(id: number, query: IFindPagingPackageDocument) {
        return this.http.get<IBaseResponsePaging<IPackageDocument>>(`${this.api}/${id}/documents`, { params: { ...query } });
    }

    cancel(id: number) {
        return this.http.post<IBaseResponseWithData<IPackageSessionProgress>>(`${this.api}/${id}/cancel`, null);
    }

    build(id: number, body: IBuildPackageSession) {
        return this.http.post<IBaseResponseWithData<IPackageBuildProgress>>(`${this.api}/${id}/build`, body);
    }

    getBuildProgress(id: number) {
        return this.http.get<IBaseResponseWithData<IPackageBuildProgress>>(`${this.api}/${id}/build-progress`);
    }

    getPackages(id: number) {
        return this.http.get<IBaseResponseWithData<IPackageBuild[]>>(`${this.api}/${id}/packages`);
    }
}
