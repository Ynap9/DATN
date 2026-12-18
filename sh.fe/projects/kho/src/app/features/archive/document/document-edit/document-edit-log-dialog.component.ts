import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { BaseComponent, SharedImports } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { IArchiveEditLog } from '@/models/archive-edit.model';
import { ArchiveDocumentService } from '@/services/archive-document.service';
import { EditLogRestoreDialogComponent } from '../../shared/edit-log-restore-dialog/edit-log-restore-dialog.component';

// Hộp Lịch sử sửa văn bản: các lần sửa mới → cũ, mỗi lần bảng Trường | Cũ | Mới + Khôi phục; đóng trả true khi đã khôi phục
@Component({
    selector: 'app-document-edit-log-dialog',
    imports: [SharedImports],
    template: `
        <div class="flex flex-col gap-4">
            <div class="text-sm text-muted-color">{{ docId }} · {{ editCount }} lần sửa</div>
            <div class="flex max-h-[60vh] flex-col gap-3 overflow-auto">
                @for (log of logs; track log.id) {
                    <div class="rounded-md border border-[var(--app-line)] p-3">
                        <div class="flex items-center gap-2">
                            <span class="text-sm font-semibold">{{ log.createdDate | date: 'dd/MM/yyyy HH:mm' }} · {{ log.createdByName ?? 'Hệ thống' }}</span>
                            @if (canRestore && !log.isInitial && log.canRestore) {
                                <p-button class="ml-auto" label="Khôi phục" icon="pi pi-replay" severity="secondary" [outlined]="true" size="small"
                                    (onClick)="openRestore(log)" />
                            }
                        </div>
                        @if (log.isInitial) {
                            <div class="mt-1 text-sm text-muted-color">Giá trị ban đầu đọc từ EAD_DOC của gói</div>
                        } @else {
                            @if (log.reason) {
                                <div class="mt-1 text-sm">Lý do: {{ log.reason }}</div>
                            }
                            <table class="mt-2 w-full text-sm">
                                <thead class="text-left text-xs text-muted-color">
                                    <tr>
                                        <th class="w-1/4 py-1 pr-3 font-medium">Trường</th>
                                        <th class="py-1 pr-3 font-medium">Cũ</th>
                                        <th class="py-1 font-medium">Mới</th>
                                    </tr>
                                </thead>
                                <tbody>
                                    @for (change of log.changes; track change.field) {
                                        <tr class="border-t border-[var(--app-line)] align-top">
                                            <td class="py-1 pr-3 text-muted-color">{{ change.label }}</td>
                                            <td class="py-1 pr-3 break-words">{{ change.oldText ?? 'Trống' }}</td>
                                            <td class="py-1 font-medium break-words">{{ change.newText ?? 'Trống' }}</td>
                                        </tr>
                                    }
                                </tbody>
                            </table>
                        }
                    </div>
                } @empty {
                    @if (loading) {
                        <div class="py-4 text-center text-sm text-muted-color"><i class="pi pi-spin pi-spinner mr-2"></i>Đang tải</div>
                    }
                }
            </div>
            <div class="flex justify-end">
                <p-button label="Đóng" severity="secondary" [outlined]="true" (onClick)="close()" />
            </div>
        </div>
    `,
})
export class DocumentEditLogDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _archiveDocumentService = inject(ArchiveDocumentService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly documentId: number = this._config.data.documentId;
    readonly docId: string = this._config.data.docId;
    readonly canRestore: boolean = this._config.data.canRestore;

    logs: IArchiveEditLog[] = [];
    private _restored = false;

    override ngOnInit(): void {
        this.load();
    }

    get editCount() {
        return this.logs.filter((log) => !log.isInitial).length;
    }

    openRestore(log: IArchiveEditLog) {
        this._dialogService
            .open(EditLogRestoreDialogComponent, { header: 'Khôi phục đặc tả văn bản', width: '44rem', modal: true, closable: true, data: { log } })
            ?.onClose.subscribe((restored) => {
                if (!restored) return;
                this._restored = true;
                this.load();
            });
    }

    close() {
        this._ref.close(this._restored);
    }

    private load() {
        this.loading = true;
        this._archiveDocumentService
            .findEditLogs(this.documentId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe({
                next: (res) => {
                    this.loading = false;
                    if (this.isResponseSucceed(res)) this.logs = res.data;
                },
                error: () => (this.loading = false),
            });
    }
}
