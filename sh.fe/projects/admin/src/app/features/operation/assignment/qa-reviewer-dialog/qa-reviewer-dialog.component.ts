import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ShSelectComponent } from '@sh/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { IQaReviewer } from '@/models/qa-assignment.model';
import { IViewProjectPair } from '@/models/project.model';
import { AssignmentService } from '@/services/assignment.service';
import { ProjectMemberService } from '@/services/project-member.service';
import { BaseComponent } from '@/shared/base/base.component';
import { MEMBER_ROLE } from '@/shared/constants/project-member.constants';
import { SharedImports } from '@/shared/import.shared';

export interface IQaReviewerDialogData {
    pair: IViewProjectPair;
    reviewers: IQaReviewer[];
}

// Số QA tối đa tải cho ô chọn (một cặp hiếm khi quá số này)
const QA_OPTION_PAGE_SIZE = 200;

// Phân một QA đang hoạt động của cặp cho các người nhập đã chọn; đóng với true khi đã lưu
@Component({
    selector: 'app-qa-reviewer-dialog',
    imports: [SharedImports, ShSelectComponent],
    templateUrl: './qa-reviewer-dialog.component.html',
})
export class QaReviewerDialogComponent extends BaseComponent implements OnInit {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _data: IQaReviewerDialogData = inject(DynamicDialogConfig).data;
    private readonly _assignmentService = inject(AssignmentService);
    private readonly _projectMemberService = inject(ProjectMemberService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly entryNames = this._data.reviewers.map((reviewer) => reviewer.fullName || reviewer.userName || reviewer.dataUserId).join(', ');
    qaOptions: { value: string; label: string }[] = [];
    // Một người: chọn sẵn QA hiện tại
    qaUserId: string | null = this._data.reviewers.length === 1 ? this._data.reviewers[0].qaUserId : null;
    saving = false;

    override ngOnInit(): void {
        const { projectId, documentTypeId } = this._data.pair;
        this._projectMemberService
            .findPaging(projectId, { documentTypeId, role: MEMBER_ROLE.QA, isActive: true, pageNumber: 1, pageSize: QA_OPTION_PAGE_SIZE })
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.qaOptions = res.data.items.map((member) => ({
                    value: member.userId,
                    label: member.fullName ? `${member.fullName} (${member.userName})` : member.userName,
                }));
            });
    }

    save() {
        if (!this.qaUserId || this.saving) return;
        const { projectId, documentTypeId } = this._data.pair;
        this.saving = true;
        this._assignmentService
            .updateQaReviewers(projectId, documentTypeId, { dataUserIds: this._data.reviewers.map((reviewer) => reviewer.dataUserId), qaUserId: this.qaUserId })
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã phân QA')) this._ref.close(true);
            });
    }

    close() {
        this._ref.close();
    }
}
