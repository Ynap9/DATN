import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Utils } from '@sh/ui';
import { DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { DownloadService } from '@/core/http/download.service';
import { IViewPluginSetup } from '@/models/plugin.model';
import { PluginService } from '@/services/plugin.service';
import { BaseComponent } from '@/shared/base/base.component';
import { SharedImports } from '@/shared/import.shared';
import { readErrorResponse } from '@/shared/utils/file-response';
import { PLUGIN_STATE, PluginStateService } from './plugin-state.service';

// Hộp thoại cài plugin ký số: nói rõ vì sao chưa ký được, tải bộ cài, kiểm tra lại; đóng với true khi plugin đã sẵn sàng
@Component({
    selector: 'app-plugin-setup-dialog',
    imports: [SharedImports],
    templateUrl: './plugin-setup-dialog.component.html',
})
export class PluginSetupDialogComponent extends BaseComponent implements OnInit {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _pluginService = inject(PluginService);
    private readonly _downloadService = inject(DownloadService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly pluginState = inject(PluginStateService);
    readonly states = PLUGIN_STATE;

    setup: IViewPluginSetup | null = null;
    downloading = false;
    checking = false;

    override ngOnInit() {
        this._pluginService
            .getSetup()
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => (this.setup = this.isResponseSucceed(res) ? res.data : null));
    }

    async recheck() {
        this.checking = true;
        const state = await this.pluginState.check();
        this.checking = false;
        if (state === PLUGIN_STATE.READY) {
            this._ref.close(true);
        }
    }

    close() {
        this._ref.close(false);
    }

    download() {
        const url = this._pluginService.setupContentUrl();
        this.downloading = true;
        this._downloadService
            .get(url)
            .pipe(
                finalize(() => (this.downloading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe(async (response) => {
                const error = await readErrorResponse(response);
                if (error) {
                    this.isResponseSucceed(error);
                    return;
                }
                Utils.makeDownload(response, url);
            });
    }
}
