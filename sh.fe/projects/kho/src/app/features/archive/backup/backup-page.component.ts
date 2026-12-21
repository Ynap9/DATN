import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { BaseComponent, PageHeader, SharedImports } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { TabsModule } from 'primeng/tabs';
import { BackupService } from '@/services/backup.service';
import { SharedService } from '@/services/shared.service';
import { backupRunUrl } from '@/shared/constants/backup.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import {
    BACKUP_EXPORT_HEADERS,
    BACKUP_EXPORT_MODE,
    BackupExportDialogComponent,
    BackupExportMode,
} from './backup-export-dialog/backup-export-dialog.component';
import { BackupIncidentTabComponent } from './backup-incident-tab/backup-incident-tab.component';
import { BackupRunTabComponent } from './backup-run-tab/backup-run-tab.component';
import { BackupStartDialogComponent } from './backup-start-dialog/backup-start-dialog.component';

const BACKUP_TABS = { RUNS: 'runs', INCIDENTS: 'incidents' } as const;

// Sao lưu bộ thứ hai và phục hồi (TT05 Đ30–31): tab Lượt sao lưu, tab Sự cố (số trên tab là sự cố chưa phục hồi xong); tab giữ trên URL
@Component({
    selector: 'app-backup-page',
    imports: [SharedImports, PageHeader, TabsModule, BackupRunTabComponent, BackupIncidentTabComponent],
    templateUrl: './backup-page.component.html',
})
export class BackupPageComponent extends BaseComponent {
    private readonly _backupService = inject(BackupService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly tabs = BACKUP_TABS;
    readonly exportModes = BACKUP_EXPORT_MODE;
    readonly breadcrumbs: MenuItem[] = [{ label: 'Bảo quản' }, { label: 'Sao lưu' }];
    readonly canUpdate = this._sharedService.isGranted(PermissionConstants.FUNCTION_BACKUP_UPDATE);

    activeTab: string =
        this._activatedRoute.snapshot.queryParamMap.get('tab') === BACKUP_TABS.INCIDENTS ? BACKUP_TABS.INCIDENTS : BACKUP_TABS.RUNS;
    unrestoredCount = 0;

    override ngOnInit(): void {
        this._backupService
            .findIncidentPaging({ pageNumber: 1, pageSize: 1, unrestored: true })
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) this.unrestoredCount = res.data.totalItems;
            });
    }

    onTabChange(value: string | number | undefined) {
        this.activeTab = String(value);
        this.router.navigate([], { relativeTo: this._activatedRoute, queryParams: { tab: this.activeTab }, replaceUrl: true });
    }

    openStart() {
        this._dialogService
            .open(BackupStartDialogComponent, { header: 'Sao lưu ngay', width: '34rem', modal: true, closable: true })
            ?.onClose.subscribe((runId?: number) => runId && this.router.navigateByUrl(backupRunUrl(runId)));
    }

    openExport(mode: BackupExportMode) {
        this._dialogService.open(BackupExportDialogComponent, {
            header: BACKUP_EXPORT_HEADERS[mode],
            width: '32rem',
            modal: true,
            closable: true,
            data: { mode },
        });
    }
}
