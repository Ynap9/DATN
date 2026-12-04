import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { DialogService, DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { TagModule } from 'primeng/tag';
import { finalize } from 'rxjs';
import { IBackgroundTaskDetail } from '@/models/background-task.model';
import { BackgroundTaskService } from '@/services/background-task.service';
import { SharedService } from '@/services/shared.service';
import { BaseComponent } from '@/shared/base/base.component';
import { AuthConstants } from '@/shared/constants/auth.constants';
import { BACKGROUND_TASK_URL } from '@/shared/constants/background-task.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { SharedImports } from '@/shared/import.shared';
import { getBackgroundTaskStatus } from '@/shared/utils/background-task-status';

interface IBackgroundTaskDetailDialogData {
    taskId: number;
    canOpenList: boolean;
}

// Mở dialog chi tiết tác vụ nền; mở từ ngoài màn Tiến độ xử lý (thông báo) thì có nút sang màn đó
export function openBackgroundTaskDetail(dialogService: DialogService, taskId: number, canOpenList = true) {
    const data: IBackgroundTaskDetailDialogData = { taskId, canOpenList };
    return dialogService.open(BackgroundTaskDetailDialogComponent, {
        header: `Chi tiết tác vụ #${taskId}`,
        width: '620px',
        breakpoints: { '700px': '95vw' },
        modal: true,
        closable: true,
        data,
    });
}

// Câu lỗi cho người dùng ai cũng thấy; khối kỹ thuật (errorDetail) và mã job chỉ Admin (BE trả errorDetail = null cho người khác)
@Component({
    selector: 'app-background-task-detail-dialog',
    imports: [SharedImports, TagModule],
    templateUrl: './background-task-detail-dialog.component.html',
})
export class BackgroundTaskDetailDialogComponent extends BaseComponent implements OnInit {
    private readonly _backgroundTaskService = inject(BackgroundTaskService);
    private readonly _sharedService = inject(SharedService);
    private readonly _router = inject(Router);
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _destroyRef = inject(DestroyRef);
    private readonly _data: IBackgroundTaskDetailDialogData = inject(DynamicDialogConfig).data;

    readonly isAdmin = this._sharedService.isSuperAdmin() || this._sharedService.roles.includes(AuthConstants.ADMIN_ROLE);
    readonly canOpenList = this._data.canOpenList && this._sharedService.isGranted(PermissionConstants.FUNCTION_BACKGROUND_TASK_VIEW);
    task?: IBackgroundTaskDetail;

    get status() {
        return this.task ? getBackgroundTaskStatus(this.task) : undefined;
    }

    get subtitle() {
        return [this.task?.projectName, this.task?.documentTypeName, this.task?.createdByFullName].filter(Boolean).join(' · ');
    }

    override ngOnInit(): void {
        this.loading = true;
        this._backgroundTaskService
            .findById(this._data.taskId)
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

    openList() {
        this._ref.close();
        this._router.navigateByUrl(BACKGROUND_TASK_URL);
    }

    close() {
        this._ref.close();
    }
}
