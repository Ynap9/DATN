import { HttpClient, HttpContext, HttpHeaders } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '@env/environment';
import { timeout } from 'rxjs';
import { SKIP_AUTH, SKIP_ERROR_TOAST } from '@/core/http/http-context';
import { IPluginCertScanResult, IPluginOpenSession, IPluginSignRequest, IPluginSignResult, IPluginStatus } from '@/models/plugin.model';
import { PLUGIN_SESSION_HEADER, PLUGIN_STATUS_TIMEOUT_MS } from '@/shared/constants/digital-signature.constants';
import { IBaseResponseWithData } from '@/shared/models/request-paging.base.models';

// Gọi plugin ký số ở máy người dùng (loopback), không qua BE. Mã phiên chỉ sống trong bộ nhớ của service, không lưu localStorage
@Injectable({
    providedIn: 'root',
})
export class PluginAgentService {
    private readonly _http = inject(HttpClient);
    private readonly _api = `${environment.pluginUrl}/api/plugin`;
    private _sessionCode: string | null = null;

    get hasSession() {
        return this._sessionCode !== null;
    }

    // Chỉ để gửi dong-phien khi đóng tab (fetch keepalive không đi qua HttpClient)
    get currentSessionCode() {
        return this._sessionCode;
    }

    // Timeout ≥ 3 giây vì cổng đóng trên Windows mất khoảng 2 giây mới báo lỗi
    getStatus() {
        return this._http.get<IBaseResponseWithData<IPluginStatus>>(`${this._api}/trang-thai`, { context: this.context() }).pipe(timeout(PLUGIN_STATUS_TIMEOUT_MS));
    }

    // Chỉ đọc metadata, không bật hộp PIN; không cache vì token có thể vừa cắm hoặc rút
    getCertificates() {
        return this._http.get<IBaseResponseWithData<IPluginCertScanResult>>(`${this._api}/chung-thu-so`, { params: { onlySignable: false }, context: this.context() });
    }

    // Plugin hiện hộp đồng ý rồi hộp PIN nên không đặt timeout
    openSession(thumbprint: string, soFile: number) {
        return this._http.post<IBaseResponseWithData<IPluginOpenSession>>(`${this._api}/ky-so/mo-phien`, { thumbprint, soFile }, { context: this.context() });
    }

    remember(sessionCode: string) {
        this._sessionCode = sessionCode;
    }

    sign(requests: IPluginSignRequest[]) {
        return this._http.post<IBaseResponseWithData<IPluginSignResult[]>>(`${this._api}/ky-so/ky`, { yeuCau: requests }, { headers: this.sessionHeaders(), context: this.context() });
    }

    closeSession() {
        const headers = this.sessionHeaders();
        this._sessionCode = null;
        return this._http.post<IBaseResponseWithData<boolean>>(`${this._api}/ky-so/dong-phien`, null, { headers, context: this.context() });
    }

    forget() {
        this._sessionCode = null;
    }

    // Kiểm quyền "mạng cục bộ" của Chrome: bị chặn thì lời gọi plugin thất bại dù plugin đang chạy
    async isLoopbackBlocked() {
        try {
            const status = await navigator.permissions.query({ name: 'loopback-network' as PermissionName });
            return status.state === 'denied';
        } catch {
            return false;
        }
    }

    private sessionHeaders() {
        return new HttpHeaders(this._sessionCode ? { [PLUGIN_SESSION_HEADER]: this._sessionCode } : {});
    }

    // Không gắn Bearer token cho plugin và không toast lỗi HTTP: màn tự phân biệt chưa cài / bị chặn
    private context() {
        return new HttpContext().set(SKIP_AUTH, true).set(SKIP_ERROR_TOAST, true);
    }
}
