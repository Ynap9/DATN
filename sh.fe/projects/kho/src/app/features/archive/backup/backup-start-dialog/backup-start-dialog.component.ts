import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { AppSelectComponent, BaseComponent, SharedImports } from '@app/ui';
import { DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { BackupService } from '@/services/backup.service';
import { BACKUP_KIND, BACKUP_KINDS } from '@/shared/constants/backup.constants';

// Chạy một lượt thủ công: Gia tăng hoặc Đầy đủ hằng tháng (loại 03 năm do hệ thống tự nâng). Đóng trả id lượt
@Component({
    selector: 'app-backup-start-dialog',
    imports: [SharedImports, AppSelectComponent],
    template: `
        <app-select label="Loại sao lưu" [formControl]="kind" [options]="kinds" optionLabel="label" optionValue="value" [required]="true" />
        <div class="mt-3 text-sm text-muted-color">
            Trong lúc sao lưu, hệ thống tạm khoá thêm, sửa, xoá của mọi người dùng. Lượt chờ các tác vụ nền khác chạy xong rồi mới bắt đầu,
            tối đa 30 phút.
            @if (kind.value === incremental) {
                Chưa có lượt đầy đủ làm nền thì lượt gia tăng tự chuyển thành đầy đủ.
            }
        </div>
        <div class="mt-6 flex justify-end gap-2">
            <p-button label="Hủy" severity="secondary" [outlined]="true" (onClick)="close()" />
            <p-button icon="pi pi-play" label="Sao lưu" [loading]="submitting" (onClick)="submit()" />
        </div>
    `,
})
export class BackupStartDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _backupService = inject(BackupService);
    private readonly _destroyRef = inject(DestroyRef);
    // Giữ nguyên khi bấm lại sau lỗi mạng để BE trả lượt cũ, không tạo lượt trùng
    private readonly _requestId = crypto.randomUUID();

    readonly incremental = BACKUP_KIND.INCREMENTAL;
    readonly kinds = BACKUP_KINDS.filter((item) => item.value !== BACKUP_KIND.THREE_YEAR_FULL);
    kind = new FormControl<number>(BACKUP_KIND.INCREMENTAL, { nonNullable: true });
    submitting = false;

    close() {
        this._ref.close();
    }

    submit() {
        this.submitting = true;
        this._backupService
            .start({ kind: this.kind.value, requestId: this._requestId })
            .pipe(
                finalize(() => (this.submitting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã bắt đầu lượt sao lưu')) this._ref.close(res.data);
            });
    }
}
