import { Component, DestroyRef, inject, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { AppCalendarComponent, AppInputTextComponent, BaseComponent, PageHeader, SharedImports, StatusBadge } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { DialogModule } from 'primeng/dialog';
import { TabsModule } from 'primeng/tabs';
import { finalize } from 'rxjs';
import { IReceiveSummary } from '@/models/submission-receive.model';
import { IRegistrationDetail } from '@/models/submission-registration.model';
import { SubmissionApprovalService } from '@/services/submission-approval.service';
import { SubmissionReceiveService } from '@/services/submission-receive.service';
import { SubmissionRegistrationService } from '@/services/submission-registration.service';
import { findBadge } from '@/shared/constants/archive.constants';
import {
    APPROVAL_MAX_LENGTH,
    APPROVAL_URL,
    CATALOG_ACCESS_MODES,
    CATALOG_SOURCES,
    CATALOG_TYPE,
    REGISTRATION_STATUS,
    REGISTRATION_STATUSES,
} from '@/shared/constants/submission.constants';
import { ApprovalMinutesComponent } from '../approval-minutes/approval-minutes.component';
import { ReceiveDetailComponent } from '../receive-detail/receive-detail.component';
import { ReceiveReportComponent } from '../receive-detail/receive-report.component';

const TABS = { INFO: 'info', CATALOG: 'catalog', RESULT: 'result', MINUTES: 'minutes', HISTORY: 'history' } as const;

// Phê duyệt một đăng ký Đã trình (TT05 Đ25.1): xem kết quả xử lý, duyệt kèm số / ngày quyết định hoặc trả về có lý do;
// đã duyệt thì lập, ký các văn bản ở tab Văn bản
@Component({
    selector: 'app-approval-detail',
    imports: [
        SharedImports,
        PageHeader,
        StatusBadge,
        TabsModule,
        DialogModule,
        AppInputTextComponent,
        AppCalendarComponent,
        ReceiveDetailComponent,
        ReceiveReportComponent,
        ApprovalMinutesComponent,
    ],
    templateUrl: './approval-detail.component.html',
})
export class ApprovalDetailComponent extends BaseComponent {
    private readonly _approvalService = inject(SubmissionApprovalService);
    private readonly _receiveService = inject(SubmissionReceiveService);
    private readonly _registrationService = inject(SubmissionRegistrationService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly tabs = TABS;
    readonly maxLength = APPROVAL_MAX_LENGTH;
    readonly registrationId = Number(this._activatedRoute.snapshot.paramMap.get('registrationId'));
    readonly minutesTab = viewChild(ApprovalMinutesComponent);

    detail: IRegistrationDetail | null = null;
    summary: IReceiveSummary | null = null;
    breadcrumbs: MenuItem[] = [{ label: 'Thu nộp' }, { label: 'Phê duyệt', routerLink: APPROVAL_URL }];
    activeTab: string = TABS.RESULT;
    minutesCount: number | null = null;
    reportVisible = false;
    acting = false;

    approveVisible = false;
    override form = new FormGroup({
        decisionNo: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(APPROVAL_MAX_LENGTH.DECISION_NO)] }),
        decisionDate: new FormControl<string | null>(null, Validators.required),
    });

    sendBackVisible = false;
    sendBackReason = new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(APPROVAL_MAX_LENGTH.SEND_BACK_REASON)] });

    override ngOnInit(): void {
        this.load();
    }

    get isProposed() {
        return this.summary?.status === REGISTRATION_STATUS.PROPOSED;
    }

    get isCompleted() {
        return this.summary?.status === REGISTRATION_STATUS.COMPLETED;
    }

    get statusBadge() {
        return findBadge(REGISTRATION_STATUSES, this.summary!.status);
    }

    get isDossierCatalog() {
        return this.detail?.catalogType === CATALOG_TYPE.DOSSIER;
    }

    optionLabel(value: string | null | undefined) {
        const options = this.isDossierCatalog ? CATALOG_ACCESS_MODES : CATALOG_SOURCES;
        return options.find((option) => option.value === value)?.label ?? value ?? '';
    }

    // Mở đúng tab việc cần làm: Đã trình xem kết quả xử lý, đã duyệt lập văn bản
    load() {
        this.loading = true;
        this._receiveService
            .findSummary(this.registrationId)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) {
                    this.router.navigateByUrl(APPROVAL_URL);
                    return;
                }
                this.summary = res.data;
                this.breadcrumbs = [{ label: 'Thu nộp' }, { label: 'Phê duyệt', routerLink: APPROVAL_URL }, { label: res.data.code ?? '' }];
                this.activeTab = this.isCompleted ? TABS.MINUTES : TABS.RESULT;
            });
        this._registrationService
            .findById(this.registrationId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) this.detail = res.data;
            });
    }

    onTabChange(value: string | number | undefined) {
        this.activeTab = String(value);
    }

    openApprove() {
        const today = new Date();
        const pad = (value: number) => String(value).padStart(2, '0');
        this.form.reset({ decisionNo: '', decisionDate: `${today.getFullYear()}-${pad(today.getMonth() + 1)}-${pad(today.getDate())}` });
        this.approveVisible = true;
    }

    approve() {
        if (this.isFormInvalid()) return;
        const { decisionNo, decisionDate } = this.form.getRawValue();
        if (!decisionNo.trim()) {
            this.messageWarning('Nhập số quyết định');
            return;
        }
        this.acting = true;
        this._approvalService
            .approve(this.registrationId, { decisionNo: decisionNo.trim(), decisionDate })
            .pipe(
                finalize(() => (this.acting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res, true, 'Đã phê duyệt đăng ký')) return;
                this.approveVisible = false;
                this.load();
            });
    }

    openSendBack() {
        this.sendBackReason.reset();
        this.sendBackVisible = true;
    }

    sendBack() {
        const reason = this.sendBackReason.value.trim();
        if (this.sendBackReason.invalid || !reason) {
            this.sendBackReason.markAsTouched();
            return;
        }
        this.acting = true;
        this._approvalService
            .sendBack(this.registrationId, reason)
            .pipe(
                finalize(() => (this.acting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                // Trả về xong đăng ký sang Đang xử lý, không còn thuộc màn Phê duyệt
                if (this.isResponseSucceed(res, true, 'Đã trả về xử lý tiếp')) this.router.navigateByUrl(APPROVAL_URL);
            });
    }
}
