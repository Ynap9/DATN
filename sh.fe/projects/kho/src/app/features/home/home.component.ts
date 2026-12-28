import { formatDate } from '@angular/common';
import { Component, DestroyRef, inject, LOCALE_ID } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { Params, RouterLink } from '@angular/router';
import { AppCalendarComponent, BaseComponent, PageHeader, SharedImports, Utils } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { distinctUntilChanged, finalize, map, skip, startWith, Subscription } from 'rxjs';
import { IDashboardActivity, IDashboardAttention, IDashboardOnTime, IDashboardPeriod, IDashboardSummary } from '@/models/dashboard.model';
import { BackupService } from '@/services/backup.service';
import { DashboardService } from '@/services/dashboard.service';
import { SharedService } from '@/services/shared.service';
import { ARCHIVE_SIGNATURE_CHECK_URL } from '@/shared/constants/archive-signature-check.constants';
import { ARCHIVE_INTEGRITY_URL, archiveIntegrityRunUrl } from '@/shared/constants/archive.constants';
import { backupRunUrl } from '@/shared/constants/backup.constants';
import { DASHBOARD_ATTENTION, DASHBOARD_PERIOD_DAYS } from '@/shared/constants/dashboard.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { APPROVAL_URL, RECEIVE_URL, REGISTRATION_STATUS, REGISTRATION_URL } from '@/shared/constants/submission.constants';
import { USAGE_REQUEST_URL } from '@/shared/constants/usage.constants';
import { formatFileSize } from '@/shared/utils/file-size';
import { readErrorResponse } from '@/shared/utils/file-response';

const DAY_MS = 24 * 60 * 60 * 1000;
const DATE_VALUE_FORMAT = 'yyyy-MM-dd';

interface AttentionRow {
    type: number;
    label: string;
    count: number;
    linkLabel: string;
    url: string;
    queryParams?: Params;
}

interface SummaryCard {
    label: string;
    value: string;
    hint?: string;
}

interface ActivityRow {
    label: string;
    value: string;
    hint?: string;
}

// Trang chủ: người có quyền xem số liệu thấy tổng quan kho, người khác chỉ thấy tiêu đề (lời chào ở thanh trên)
@Component({
    selector: 'app-home',
    imports: [SharedImports, PageHeader, AppCalendarComponent, RouterLink],
    templateUrl: './home.component.html',
})
export class HomeComponent extends BaseComponent {
    private readonly _dashboardService = inject(DashboardService);
    private readonly _backupService = inject(BackupService);
    private readonly _destroyRef = inject(DestroyRef);
    private readonly _locale = inject(LOCALE_ID);
    private _activitySubscription?: Subscription;

    readonly canView = inject(SharedService).isGranted(PermissionConstants.FUNCTION_DASHBOARD_VIEW);
    readonly breadcrumbs: MenuItem[] = this.canView ? [{ label: 'Tổng quan' }, { label: 'Trang chủ' }] : [];

    period = new FormControl<string[]>(
        [
            formatDate(Date.now() - (DASHBOARD_PERIOD_DAYS - 1) * DAY_MS, DATE_VALUE_FORMAT, this._locale),
            formatDate(Date.now(), DATE_VALUE_FORMAT, this._locale),
        ],
        { nonNullable: true },
    );
    cards: SummaryCard[] = this.toCards(null);
    attentions: AttentionRow[] | null = null;
    attentionLoading = false;
    activities: ActivityRow[] | null = null;
    exporting = false;

    override ngOnInit(): void {
        if (!this.canView) return;

        // Ô ngày tự phát lại giá trị đang có lúc mở màn: chỉ nạp lại khi khoảng ngày thật sự đổi
        this.period.valueChanges
            .pipe(
                startWith(this.period.value),
                map((value) => value.join()),
                distinctUntilChanged(),
                skip(1),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe(() => this.loadActivity());
        this._dashboardService
            .findSummary()
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) this.cards = this.toCards(res.data);
            });
        this.attentionLoading = true;
        this._dashboardService
            .findAttention()
            .pipe(
                finalize(() => (this.attentionLoading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.attentions = this.toAttentionRows(res.data);
                const backup = res.data.find((item) => item.type === DASHBOARD_ATTENTION.BACKUP_NOT_PASSED);
                if (backup?.refId) this.loadBackupDate(backup.refId);
            });
        this.loadActivity();
    }

    loadActivity() {
        // Huỷ lượt nạp đang chạy: kỳ cũ trả về sau không được đè kỳ mới
        this._activitySubscription?.unsubscribe();
        this.loading = true;
        this._activitySubscription = this._dashboardService
            .findActivity(this.toPeriod())
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe({
                next: (res) => (this.activities = this.isResponseSucceed(res) ? this.toActivityRows(res.data) : null),
                // Bỏ số của kỳ trước, không để hiện dưới khoảng ngày mới
                error: () => (this.activities = null),
            });
    }

    // Đóng lịch khi mới chọn một ngày: đưa ô về khoảng đang xem
    onPeriodClose() {
        this.period.setValue([...this.period.value]);
    }

    export() {
        this.exporting = true;
        this._dashboardService
            .export(this.toPeriod())
            .pipe(
                finalize(() => (this.exporting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe(async (response) => {
                const error = await readErrorResponse(response);
                if (error) {
                    this.isResponseSucceed(error);
                    return;
                }
                Utils.makeDownload(response, this._dashboardService.api);
            });
    }

    toNumber(value: number): string {
        return value.toLocaleString('vi-VN', { maximumFractionDigits: 1 });
    }

    private toPeriod(): IDashboardPeriod {
        const [fromDate, toDate] = this.period.value;
        return { fromDate, toDate };
    }

    private loadBackupDate(runId: number) {
        this._backupService
            .findRun(runId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                const row = this.attentions?.find((item) => item.type === DASHBOARD_ATTENTION.BACKUP_NOT_PASSED);
                if (row && this.isResponseSucceed(res, false)) row.label += ` (${formatDate(res.data.startedDate, 'dd/MM', this._locale)})`;
            });
    }

    private toCards(summary: IDashboardSummary | null): SummaryCard[] {
        const value = (count?: number) => (count === undefined ? '—' : this.toNumber(count));
        return [
            { label: 'Phông', value: value(summary?.fondsCount) },
            {
                label: 'Hồ sơ Đang lưu',
                value: value(summary ? summary.dossierCount + summary.packageCount : undefined),
                hint: summary ? this.dossierHint(summary.dossierCount, summary.packageCount) : undefined,
            },
            { label: 'Văn bản', value: value(summary?.documentCount) },
            { label: 'Tổng số trang', value: value(summary?.pageCount) },
            { label: 'Dung lượng', value: summary ? formatFileSize(summary.totalSize) : '—' },
            { label: 'Xem xét hủy', value: value(summary?.disposalReviewCount), hint: 'hồ sơ' },
            { label: 'Đã hủy', value: value(summary?.destroyedCount), hint: 'hồ sơ' },
        ];
    }

    private toAttentionRows(items: IDashboardAttention[]): AttentionRow[] {
        const rows: AttentionRow[] = [];
        for (const item of items) {
            const row = { type: item.type, label: item.typeName, count: item.count };
            switch (item.type) {
                case DASHBOARD_ATTENTION.REGISTRATION_OVERDUE:
                    rows.push({
                        ...row,
                        linkLabel: 'Đăng ký nộp',
                        url: REGISTRATION_URL,
                        queryParams: { status: REGISTRATION_STATUS.WAITING_CONFIRM },
                    });
                    break;
                case DASHBOARD_ATTENTION.APPROVAL_OVERDUE:
                    rows.push({ ...row, linkLabel: 'Phê duyệt', url: APPROVAL_URL });
                    break;
                case DASHBOARD_ATTENTION.PROCESSING_OVERDUE:
                    rows.push({
                        ...row,
                        linkLabel: 'Tiếp nhận',
                        url: RECEIVE_URL,
                        queryParams: { status: REGISTRATION_STATUS.PROCESSING },
                    });
                    break;
                case DASHBOARD_ATTENTION.REQUEST_OVERDUE:
                    rows.push({ ...row, linkLabel: 'Phiếu yêu cầu', url: USAGE_REQUEST_URL, queryParams: { overdue: true } });
                    break;
                case DASHBOARD_ATTENTION.BACKUP_NOT_PASSED:
                    rows.push({ ...row, linkLabel: 'Sao lưu', url: backupRunUrl(item.refId!) });
                    break;
                case DASHBOARD_ATTENTION.INTEGRITY_PENDING:
                    // Một lượt thì mở thẳng lượt đó, nhiều lượt thì mở danh sách đợt kiểm
                    rows.push(
                        item.count === 1
                            ? { ...row, linkLabel: 'Kiểm tra tài liệu', url: archiveIntegrityRunUrl(item.refId!) }
                            : { ...row, linkLabel: 'Kiểm tra tài liệu', url: ARCHIVE_INTEGRITY_URL, queryParams: { tab: 'runs' } },
                    );
                    break;
                case DASHBOARD_ATTENTION.SIGNATURE_REVOKED:
                case DASHBOARD_ATTENTION.SIGNATURE_INVALID:
                case DASHBOARD_ATTENTION.SIGNATURE_EXPIRED:
                case DASHBOARD_ATTENTION.SIGNATURE_EXPIRING: {
                    // Bốn loại chữ ký cùng một màn xử lý nên gộp một dòng
                    const signature = rows.find((r) => r.url === ARCHIVE_SIGNATURE_CHECK_URL);
                    if (signature) {
                        signature.label = 'Chữ ký cần xử lý';
                        signature.count += item.count;
                    } else {
                        rows.push({ ...row, linkLabel: 'Kiểm chữ ký định kỳ', url: ARCHIVE_SIGNATURE_CHECK_URL });
                    }
                    break;
                }
            }
        }
        return rows;
    }

    private toActivityRows(activity: IDashboardActivity): ActivityRow[] {
        const sum = (key: 'total' | 'doneCount' | 'rejectedCount' | 'cancelledCount') =>
            activity.requests.reduce((total, item) => total + item[key], 0);
        const [done, rejected, cancelled] = [sum('doneCount'), sum('rejectedCount'), sum('cancelledCount')];
        const results = [
            `${this.toNumber(done)} đã trả kết quả`,
            `${this.toNumber(rejected)} từ chối`,
            `${this.toNumber(sum('total') - done - rejected - cancelled)} đang xử lý`,
            `${this.toNumber(cancelled)} độc giả hủy`,
        ];
        return [
            { label: 'Đăng ký nộp hoàn thành', value: this.toNumber(activity.completedRegistrationCount) },
            {
                label: 'Hồ sơ tiếp nhận vào kho',
                value: this.toNumber(activity.receivedDossierCount + activity.receivedPackageCount),
                hint: this.dossierHint(activity.receivedDossierCount, activity.receivedPackageCount),
            },
            {
                label: 'Phiếu đọc / sao chép / cung cấp thông tin',
                value: activity.requests.map((item) => this.toNumber(item.total)).join(' / '),
                hint: sum('total') ? results.join(' · ') : undefined,
            },
            { label: 'Phiếu trả kết quả đúng hạn', value: this.toOnTimeText(activity.requestOnTime) },
            { label: 'Đăng ký nộp trả lời đúng hạn', value: this.toOnTimeText(activity.registrationOnTime) },
            { label: 'Độc giả mới', value: this.toNumber(activity.newReaderCount) },
            {
                label: 'Lượt sao lưu đạt / không đạt',
                value: `${this.toNumber(activity.backupPassedCount)} / ${this.toNumber(activity.backupNotPassedCount)}`,
            },
            { label: 'Lượt kiểm toàn vẹn có lỗi', value: this.toNumber(activity.integrityErrorRunCount) },
            {
                label: 'Chữ ký sắp hết hạn bảo vệ',
                value: activity.signatureExpiringCount === null ? 'Chưa kiểm trong kỳ' : this.toNumber(activity.signatureExpiringCount),
            },
        ];
    }

    private toOnTimeText(value: IDashboardOnTime): string {
        if (value.percent === null) return 'Chưa có';
        return `${this.toNumber(value.onTimeCount)} / ${this.toNumber(value.total)} · ${this.toNumber(value.percent)}%`;
    }

    private dossierHint(dossierCount: number, packageCount: number): string | undefined {
        return packageCount ? `${this.toNumber(dossierCount)} hồ sơ · ${this.toNumber(packageCount)} gói tài liệu` : undefined;
    }
}
