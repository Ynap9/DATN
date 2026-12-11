import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { IPluginStatus, IViewPluginVersion } from '@/models/plugin.model';
import { PluginService } from '@/services/plugin.service';
import { PluginAgentService } from '@/services/plugin-agent.service';

export const PLUGIN_STATE = {
    CHECKING: 'checking',
    READY: 'ready',
    NOT_INSTALLED: 'not-installed',
    BLOCKED: 'blocked',
    OUTDATED: 'outdated',
} as const;

export type PluginState = (typeof PLUGIN_STATE)[keyof typeof PLUGIN_STATE];

// Trạng thái plugin ở máy người dùng, dùng chung cho banner và màn ký; gốc để không dò lại mỗi lần chuyển màn
@Injectable({ providedIn: 'root' })
export class PluginStateService {
    private readonly _agent = inject(PluginAgentService);
    private readonly _pluginService = inject(PluginService);

    state: PluginState = PLUGIN_STATE.CHECKING;
    // Hộp thoại cài plugin chỉ tự bật một lần mỗi phiên làm việc; người dùng vẫn mở lại được bằng chip trạng thái
    hasPrompted = false;
    status: IPluginStatus | null = null;
    version: IViewPluginVersion | null = null;

    // Phân biệt: gọi được; không kết nối (chưa cài / chưa chạy); Chrome chặn quyền mạng cục bộ; phiên bản lỗi thời
    async check(): Promise<PluginState> {
        this.state = PLUGIN_STATE.CHECKING;
        this.status = null;
        this.version = null;

        try {
            this.status = (await firstValueFrom(this._agent.getStatus())).data;
        } catch {
            this.state = (await this._agent.isLoopbackBlocked()) ? PLUGIN_STATE.BLOCKED : PLUGIN_STATE.NOT_INSTALLED;
            return this.state;
        }

        try {
            this.version = (await firstValueFrom(this._pluginService.getVersion(this.status.phienBan))).data;
            this.state = this.version.isSupported ? PLUGIN_STATE.READY : PLUGIN_STATE.OUTDATED;
        } catch {
            // Không hỏi được máy chủ thì không kết luận lỗi thời: để plugin tự từ chối nếu giao thức lệch
            this.state = PLUGIN_STATE.READY;
        }
        return this.state;
    }
}
