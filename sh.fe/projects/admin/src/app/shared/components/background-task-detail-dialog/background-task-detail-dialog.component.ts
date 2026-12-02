import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { DialogService, DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { TagModule } from 'primeng/tag';
import { finalize } from 'rxjs';
import { IBackgroundTaskDetail } from '@/models/background-task.model';
import { BackgroundTaskService } from '@/services/background-task.service';
import { BaseComponent } from '@/shared/base/base.component';
import { BACKGROUND_TASK_KIND_LABELS, BACKGROUND_TASK_STATUSES } from '@/shared/constants/background-task.constants';
import { SharedImports } from '@/shared/import.shared';

// Mở dialog chi tiết tác vụ nền (Admin mở từ thông báo lỗi có backgroundTaskId)
export function openBackgroundTaskDetail(dialogService: DialogService, taskId: number) {
    return dialogService.open(BackgroundTaskDetailDialogComponent, {
        header: `Chi tiết tác vụ #${taskId}`,
        width: '620px',
        breakpoints: { '700px': '95vw' },
        modal: true,
        closable: true,
        data: taskId,
    });
}

// Thông tin chạy + khối lỗi kỹ thuật; khối lỗi chỉ có khi API trả errorDetail (Admin)
@Component({
    selector: 'app-background-task-detail-dialog',
    imports: [SharedImports, TagModule],
    templateUrl: './background-task-detail-dialog.component.html',
})
export class BackgroundTaskDetailDialogComponent extends BaseComponent implements OnInit {
    private readonly _backgroundTaskService = inject(BackgroundTaskService);
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _destroyRef = inject(DestroyRef);
    private readonly _taskId: number = inject(DynamicDialogConfig).data;

    task?: IBackgroundTaskDetail;

    get kindLabel() {
        return this.task ? (BACKGROUND_TASK_KIND_LABELS[this.task.kind] ?? this.task.kind) : '';
    }

    get status() {
        return BACKGROUND_TASK_STATUSES.find((item) => item.value === this.task?.status);
    }

    get pairText() {
        return [this.task?.projectName, this.task?.documentTypeName].filter(Boolean).join(' · ') || '—';
    }

    override ngOnInit(): void {
        this.loading = true;
        this._backgroundTaskService
            .findById(this._taskId)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) {
                    this.task = res.data;
                }
            });
    }

    close() {
        this._ref.close();
    }
}
