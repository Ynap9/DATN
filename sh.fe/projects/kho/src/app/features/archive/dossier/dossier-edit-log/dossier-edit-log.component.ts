import { Component, DestroyRef, effect, inject, input, output, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { BaseComponent, SharedImports } from '@app/ui';
import { IArchiveEditLog } from '@/models/archive-edit.model';
import { ArchiveDossierService } from '@/services/archive-dossier.service';
import { ARCHIVE_EDIT_LOG_KIND } from '@/shared/constants/archive.constants';
import { EditLogRestoreDialogComponent } from '../../shared/edit-log-restore-dialog/edit-log-restore-dialog.component';

// Tab Lịch sử sửa của hồ sơ: trái là các lần sửa (mới → cũ, cuối là Giá trị ban đầu), phải là bảng Trường | Cũ | Mới của dòng đang chọn
@Component({
    selector: 'app-dossier-edit-log',
    imports: [SharedImports],
    templateUrl: './dossier-edit-log.component.html',
})
export class DossierEditLogComponent extends BaseComponent {
    private readonly _archiveDossierService = inject(ArchiveDossierService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly dossierId = input.required<number>();
    // Có quyền sửa và hồ sơ Đang lưu
    readonly canRestore = input(false);
    readonly restored = output<void>();

    readonly kinds = ARCHIVE_EDIT_LOG_KIND;

    logs: IArchiveEditLog[] = [];
    selected: IArchiveEditLog | null = null;

    constructor() {
        super();
        effect(() => {
            this.dossierId();
            untracked(() => this.load());
        });
    }

    // "n trường", "Khôi phục · n trường" hoặc "Chuyển nhóm"
    summary(log: IArchiveEditLog) {
        if (log.isInitial) return 'Giá trị ban đầu';
        if (log.kind === ARCHIVE_EDIT_LOG_KIND.MOVE_GROUP) return 'Chuyển nhóm';
        const count = `${log.changes.length} trường`;
        return log.kind === ARCHIVE_EDIT_LOG_KIND.RESTORE ? `Khôi phục · ${count}` : count;
    }

    // Dòng phụ: lý do, nhóm cũ → mới khi chuyển nhóm, ghi chú của dòng ban đầu
    detail(log: IArchiveEditLog) {
        if (log.isInitial) return log.note;
        if (log.kind === ARCHIVE_EDIT_LOG_KIND.MOVE_GROUP && log.changes.length) return `${log.changes[0].oldText ?? ''} → ${log.changes[0].newText ?? ''}`;
        return log.reason;
    }

    isRestorable(log: IArchiveEditLog) {
        return this.canRestore() && !log.isInitial && log.canRestore;
    }

    openRestore(log: IArchiveEditLog) {
        this._dialogService
            .open(EditLogRestoreDialogComponent, { header: 'Khôi phục đặc tả hồ sơ', width: '44rem', modal: true, closable: true, data: { log } })
            ?.onClose.subscribe((restored) => {
                if (!restored) return;
                this.load();
                this.restored.emit();
            });
    }

    // Tải lại danh sách lần sửa; chi tiết hồ sơ gọi sau khi chuyển nhóm
    load() {
        this.loading = true;
        this._archiveDossierService
            .findEditLogs(this.dossierId())
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe({
                next: (res) => {
                    this.loading = false;
                    if (!this.isResponseSucceed(res)) return;
                    this.logs = res.data;
                    this.selected = this.logs[0] ?? null;
                },
                error: () => (this.loading = false),
            });
    }
}
