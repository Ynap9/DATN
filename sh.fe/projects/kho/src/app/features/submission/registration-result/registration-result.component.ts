import { Component, DestroyRef, inject, Input } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { BaseComponent, SharedImports, StatusBadge } from '@app/ui';
import { finalize, Subscription, timer } from 'rxjs';
import { IReturnZip, IViewAgencyMinutes } from '@/models/submission-approval.model';
import { SubmissionApprovalService } from '@/services/submission-approval.service';
import { formatFileSize } from '@/shared/constants/archive.constants';
import {
    MINUTES_FILE_VERSION,
    MINUTES_KINDS,
    MINUTES_SIGNED_ACCEPT,
    MINUTES_STATUS,
    minutesBadge,
    RETURN_ZIP_POLL_MS,
    RETURN_ZIP_STATUS,
} from '@/shared/constants/submission.constants';

// Kết quả phê duyệt cho cơ quan nộp (TT05 Đ25.4b, 25.5): tải văn bản lưu trữ đã ký, tải lên biên bản đã ký phía mình, tải ZIP hồ sơ không đạt
@Component({
    selector: 'app-registration-result',
    imports: [SharedImports, StatusBadge],
    templateUrl: './registration-result.component.html',
})
export class RegistrationResultComponent extends BaseComponent {
    private readonly _approvalService = inject(SubmissionApprovalService);
    private readonly _destroyRef = inject(DestroyRef);
    private _pollSubscription?: Subscription;

    @Input({ required: true }) registrationId!: number;
    @Input() decisionNo?: string;
    @Input() decisionDate?: string;

    readonly accept = MINUTES_SIGNED_ACCEPT;
    readonly version = MINUTES_FILE_VERSION;
    readonly formatFileSize = formatFileSize;

    minutes: IViewAgencyMinutes[] = [];
    returnZip: IReturnZip | null = null;
    uploadingId: number | null = null;
    requestingZip = false;

    override ngOnInit(): void {
        this.loadMinutes();
        this.loadReturnZip();
    }

    get isZipRunning() {
        return this.returnZip?.status === RETURN_ZIP_STATUS.WAITING || this.returnZip?.status === RETURN_ZIP_STATUS.RUNNING;
    }

    get isZipReady() {
        return this.returnZip?.status === RETURN_ZIP_STATUS.READY;
    }

    get zipButtonLabel() {
        const count = this.returnZip?.failedDossierCount ?? 0;
        if (this.isZipRunning) return 'Đang nén hồ sơ không đạt';
        return this.isZipReady ? `Tải hồ sơ không đạt (${count})` : `Nén hồ sơ không đạt (${count})`;
    }

    label(kind: number) {
        return MINUTES_KINDS.find((item) => item.value === kind)?.label ?? '';
    }

    badge(item: IViewAgencyMinutes) {
        return item.needAgencySign && item.status === MINUTES_STATUS.ARCHIVE_SIGNED
            ? { label: 'Chờ cơ quan ký', tone: 'amber' as const }
            : minutesBadge(item.status, item.needAgencySign);
    }

    loadMinutes() {
        this.loading = true;
        this._approvalService
            .findAgencyMinutes(this.registrationId)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) this.minutes = res.data;
            });
    }

    // Đang nén thì hỏi lại; cơ quan nộp không có quyền xem tác vụ nền nên không nghe SignalR
    loadReturnZip() {
        this._approvalService
            .findReturnZip(this.registrationId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) this.applyZip(res.data);
            });
    }

    // Link tải là link tạm nên lấy mới lúc bấm; ZIP lỗi / chưa có thì yêu cầu nén rồi theo dõi tới khi xong
    downloadZip() {
        this.requestingZip = true;
        const isReady = this.isZipReady;
        const request = isReady ? this._approvalService.findReturnZip(this.registrationId) : this._approvalService.requestReturnZip(this.registrationId);
        request
            .pipe(
                finalize(() => (this.requestingZip = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                if (res.data.downloadUrl) window.open(res.data.downloadUrl, '_blank', 'noopener');
                if (!isReady) this.loadReturnZip();
            });
    }

    download(item: IViewAgencyMinutes, version: number) {
        this._approvalService
            .findMinutesFileUrl(item.id, version)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) window.open(res.data.url, '_blank', 'noopener');
            });
    }

    onSignedSelected(event: Event, item: IViewAgencyMinutes) {
        const input = event.target as HTMLInputElement;
        const file = input.files?.[0];
        input.value = '';
        if (!file) return;
        this.uploadingId = item.id;
        this._approvalService
            .uploadAgencySigned(item.id, file)
            .pipe(
                finalize(() => (this.uploadingId = null)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã tải lên bản cơ quan ký')) this.loadMinutes();
            });
    }

    private applyZip(zip: IReturnZip) {
        this.returnZip = zip;
        this._pollSubscription?.unsubscribe();
        if (this.isZipRunning) {
            this._pollSubscription = timer(RETURN_ZIP_POLL_MS)
                .pipe(takeUntilDestroyed(this._destroyRef))
                .subscribe(() => this.loadReturnZip());
        }
    }
}
