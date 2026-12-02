import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { DialogService, DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { TagModule } from 'primeng/tag';
import { finalize } from 'rxjs';
import { INotification, IReturnedSubmission } from '@/models/notification.model';
import { NotificationService } from '@/services/notification.service';
import { BaseComponent } from '@/shared/base/base.component';
import { PROJECT_URL } from '@/shared/constants/project.constants';
import { SUBMISSION_CHECK_STATUS } from '@/shared/constants/submission.constants';
import { SharedImports } from '@/shared/import.shared';

// Mở dialog văn bản bị QA trả lại của một thông báo QA_RETURNED (đủ cặp dự án / loại văn bản)
export function openReturnedSubmissions(dialogService: DialogService, notification: INotification) {
    return dialogService.open(ReturnedSubmissionsDialogComponent, {
        header: notification.title,
        width: '860px',
        breakpoints: { '960px': '95vw' },
        modal: true,
        closable: true,
        data: notification,
    });
}

// Danh sách văn bản trong thông báo, đọc lại lượt QA Không đạt mới nhất; văn bản đã xoá BE không trả
@Component({
    selector: 'app-returned-submissions-dialog',
    imports: [SharedImports, TagModule],
    templateUrl: './returned-submissions-dialog.component.html',
})
export class ReturnedSubmissionsDialogComponent extends BaseComponent implements OnInit {
    private readonly _notificationService = inject(NotificationService);
    private readonly _router = inject(Router);
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _destroyRef = inject(DestroyRef);
    readonly notification: INotification = inject(DynamicDialogConfig).data;

    submissions: IReturnedSubmission[] = [];

    get pairText() {
        return [this.notification.projectName, this.notification.documentTypeName].filter(Boolean).join(' · ');
    }

    private get listUrl() {
        return `${PROJECT_URL}/${this.notification.projectId}/metadata/${this.notification.documentTypeId}`;
    }

    override ngOnInit(): void {
        this.loading = true;
        this._notificationService
            .findReturnedSubmissions(this.notification.id)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) {
                    this.submissions = res.data;
                }
            });
    }

    // Hộp › hồ sơ; thiếu hộp thì "(Không có hộp)"
    locationOf(submission: IReturnedSubmission) {
        const box = submission.box || '(Không có hộp)';
        return submission.profileRange ? `${box} › ${submission.profileRange}` : box;
    }

    openSubmission(submission: IReturnedSubmission) {
        this._ref.close();
        this._router.navigateByUrl(`${this.listUrl}/check/${submission.submissionId}`);
    }

    openReturnedList() {
        this._ref.close();
        this._router.navigate([this.listUrl], { queryParams: { statusCheck: SUBMISSION_CHECK_STATUS.RETURNED } });
    }

    close() {
        this._ref.close();
    }
}
