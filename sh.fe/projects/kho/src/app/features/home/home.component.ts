import { formatDate } from '@angular/common';
import { Component, DestroyRef, inject, LOCALE_ID } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormsModule } from '@angular/forms';
import { Params, RouterLink } from '@angular/router';
import { AppCalendarComponent, BaseComponent, PageHeader, SharedImports, Utils } from '@app/ui';
import { SelectButtonModule } from 'primeng/selectbutton';
import { distinctUntilChanged, finalize, map, skip, startWith, Subscription } from 'rxjs';
import { IDashboardActivity, IDashboardAttention, IDashboardPeriod, IDashboardSummary, IHomeChart, IHomePart } from '@/models/dashboard.model';
import { BackupService } from '@/services/backup.service';
import { DashboardService } from '@/services/dashboard.service';
import { SharedService } from '@/services/shared.service';
import { ARCHIVE_SIGNATURE_CHECK_URL } from '@/shared/constants/archive-signature-check.constants';
import { ARCHIVE_INTEGRITY_URL, archiveIntegrityRunUrl } from '@/shared/constants/archive.constants';
import { backupRunUrl } from '@/shared/constants/backup.constants';
import {
    DASHBOARD_ATTENTION,
    DASHBOARD_CHART_GROUPS,
    DASHBOARD_CHART_MODE,
    DASHBOARD_CHART_MODE_OPTIONS,
    DASHBOARD_PERIOD_DAYS,
    DASHBOARD_PUBLISH_COLORS,
    DASHBOARD_REQUEST_COLORS,
    DASHBOARD_TOP_DOCUMENT_TYPES,
    DashboardChartMode,
} from '@/shared/constants/dashboard.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { APPROVAL_URL, RECEIVE_URL, REGISTRATION_STATUS, REGISTRATION_URL } from '@/shared/constants/submission.constants';
import { USAGE_REQUEST_URL } from '@/shared/constants/usage.constants';
import { formatFileSize } from '@/shared/utils/file-size';
import { readErrorResponse } from '@/shared/utils/file-response';
import { HomeDailyChartComponent } from './home-daily-chart/home-daily-chart.component';
import { HomeDonutComponent } from './home-donut/home-donut.component';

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

interface StatCard {
    label: string;
    icon: string;
    tone: 'accent' | 'blue' | 'green' | 'amber';
    value: string;
    unit?: string;
    note: string;
}

interface BarRow {
    label: string;
    value: number;
    width: number;
}

interface RequestRow {
    label: string;
    total: number;
    parts: { width: number; color: string }[];
}

interface ActivityRow {
    label: string;
    value: string;
}

// Trang chủ: người có quyền xem số liệu thấy tổng quan kho, người khác chỉ thấy tiêu đề (lời chào ở thanh trên)
@Component({
    selector: 'app-home',
    imports: [SharedImports, FormsModule, PageHeader, AppCalendarComponent, RouterLink, SelectButtonModule, HomeDailyChartComponent, HomeDonutComponent],
    templateUrl: './home.component.html',
    styleUrl: './home.component.scss',
})
export class HomeComponent extends BaseComponent {
    private readonly _dashboardService = inject(DashboardService);
    private readonly _backupService = inject(BackupService);
    private readonly _destroyRef = inject(DestroyRef);
    private readonly _locale = inject(LOCALE_ID);
    private _activitySubscription?: Subscription;

    readonly canView = inject(SharedService).isGranted(PermissionConstants.FUNCTION_DASHBOARD_VIEW);
    readonly chartModeOptions = DASHBOARD_CHART_MODE_OPTIONS;

    period = new FormControl<string[]>(
        [
            formatDate(Date.now() - (DASHBOARD_PERIOD_DAYS - 1) * DAY_MS, DATE_VALUE_FORMAT, this._locale),
            formatDate(Date.now(), DATE_VALUE_FORMAT, this._locale),
        ],
        { nonNullable: true },
    );
    summary: IDashboardSummary | null = null;
    activity: IDashboardActivity | null = null;
    cards: StatCard[] = this.toCards();
    publishParts: IHomePart[] = [];
    documentTypes: BarRow[] = [];
    chartMode: DashboardChartMode = DASHBOARD_CHART_MODE.RECEIVED;
    chart: IHomeChart | null = null;
    requestRows: RequestRow[] = [];
    requestLegend: IHomePart[] = [];
    attentions: AttentionRow[] | null = null;
    attentionLoading = false;
    activityRows: ActivityRow[] = [];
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
                if (!this.isResponseSucceed(res)) return;
                this.summary = res.data;
                this.publishParts = res.data.publishLevels.map((item) => ({ label: item.levelName, value: item.count, color: DASHBOARD_PUBLISH_COLORS[item.level] }));
                this.documentTypes = this.toDocumentTypes(res.data);
                this.cards = this.toCards();
                this.activityRows = this.toActivityRows();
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
                next: (res) => this.showActivity(this.isResponseSucceed(res) ? res.data : null),
                // Bỏ số của kỳ trước, không để hiện dưới khoảng ngày mới
                error: () => this.showActivity(null),
            });
    }

    onChartModeChange(mode: DashboardChartMode) {
        this.chartMode = mode;
        this.chart = this.toChart();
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

    private showActivity(activity: IDashboardActivity | null) {
        this.activity = activity;
        this.cards = this.toCards();
        this.chart = this.toChart();
        this.activityRows = this.toActivityRows();
        const requests = activity?.requests ?? [];
        const max = Math.max(1, ...requests.map((item) => item.total));
        // Đang xử lý là mọi phiếu chưa có kết quả cuối
        const results = requests.map((item) => ({
            done: item.doneCount,
            open: item.total - item.doneCount - item.rejectedCount - item.cancelledCount,
            rejected: item.rejectedCount,
            cancelled: item.cancelledCount,
        }));
        const kinds = [
            { key: 'done', label: 'Đã trả', color: '--app-accent' },
            { key: 'open', label: 'Đang xử lý', color: '--app-amber' },
            { key: 'rejected', label: 'Từ chối', color: '--app-red' },
            { key: 'cancelled', label: 'Độc giả hủy', color: '--app-line-strong' },
        ] as const;
        this.requestRows = requests.map((item, index) => ({
            label: item.kindName,
            total: item.total,
            parts: kinds.filter((kind) => results[index][kind.key]).map((kind) => ({ width: (results[index][kind.key] / max) * 100, color: kind.color })),
        }));
        this.requestLegend = kinds.map((kind) => ({ label: kind.label, color: kind.color, value: results.reduce((sum, item) => sum + item[kind.key], 0) }));
    }

    private toCards(): StatCard[] {
        const { summary, activity } = this;
        const [size, sizeUnit] = summary ? formatFileSize(summary.totalSize).split(' ') : ['—'];
        const requestTotal = activity?.requests.reduce((sum, item) => sum + item.total, 0);
        const requestDone = activity?.requests.reduce((sum, item) => sum + item.doneCount, 0) ?? 0;
        const onTime = activity ? activity.requestOnTime.onTimeCount + activity.registrationOnTime.onTimeCount : 0;
        const answered = activity ? activity.requestOnTime.total + activity.registrationOnTime.total : 0;
        const value = (count?: number) => (count === undefined ? '—' : this.toNumber(count));
        return [
            {
                label: 'Hồ sơ đang lưu',
                icon: 'pi pi-folder',
                tone: 'accent',
                value: value(summary ? summary.dossierCount + summary.packageCount : undefined),
                note: summary ? `Thuộc ${this.toNumber(summary.fondsCount)} phông${summary.packageCount ? ` · ${this.toNumber(summary.packageCount)} gói tài liệu` : ''}` : '',
            },
            {
                label: 'Văn bản',
                icon: 'pi pi-file',
                tone: 'blue',
                value: value(summary?.documentCount),
                note: summary ? `${this.toNumber(summary.pageCount)} trang` : '',
            },
            {
                label: 'Dung lượng',
                icon: 'pi pi-database',
                tone: 'accent',
                value: size,
                unit: sizeUnit,
                note: summary?.documentCount ? `${formatFileSize(summary.totalSize / summary.documentCount)} mỗi văn bản` : '',
            },
            {
                label: 'Vào kho trong kỳ',
                icon: 'pi pi-inbox',
                tone: 'green',
                value: value(activity ? activity.receivedDossierCount + activity.receivedPackageCount : undefined),
                unit: activity ? 'hồ sơ' : undefined,
                note: activity ? `${this.toNumber(activity.completedRegistrationCount)} đăng ký nộp hoàn thành` : '',
            },
            {
                label: 'Phiếu trong kỳ',
                icon: 'pi pi-users',
                tone: 'amber',
                value: value(requestTotal),
                note: activity ? `${this.toNumber(requestDone)} đã trả · ${this.toNumber(activity.newReaderCount)} độc giả mới` : '',
            },
            {
                label: 'Trả lời đúng hạn',
                icon: 'pi pi-clock',
                tone: 'green',
                value: answered ? this.toNumber((onTime / answered) * 100) : '—',
                unit: answered ? '%' : undefined,
                note: activity
                    ? `${activity.requestOnTime.onTimeCount}/${activity.requestOnTime.total} phiếu · ${activity.registrationOnTime.onTimeCount}/${activity.registrationOnTime.total} đăng ký`
                    : '',
            },
        ];
    }

    private toDocumentTypes(summary: IDashboardSummary): BarRow[] {
        const top = summary.documentTypes.slice(0, DASHBOARD_TOP_DOCUMENT_TYPES);
        // Gồm cả văn bản chưa có loại
        const others = summary.documentCount - top.reduce((sum, item) => sum + item.count, 0);
        const rows = top.map((item) => ({ label: item.typeName, value: item.count }));
        if (others > 0) rows.push({ label: 'Loại khác', value: others });
        const max = Math.max(1, ...rows.map((row) => row.value));
        return rows.map((row) => ({ ...row, width: (row.value / max) * 100 }));
    }

    // BE chỉ trả ngày có phát sinh nên điền 0 cho ngày trống; kỳ dài thì gộp nhiều ngày một cột, tính lùi từ ngày cuối
    private toChart(): IHomeChart | null {
        const activity = this.activity;
        if (!activity) return null;
        const start = Date.parse(`${activity.fromDate.slice(0, 10)}T00:00:00Z`);
        const dayCount = Math.round((Date.parse(`${activity.toDate.slice(0, 10)}T00:00:00Z`) - start) / DAY_MS) + 1;
        const { groupDays } = DASHBOARD_CHART_GROUPS.find((group) => dayCount <= group.maxDays)!;
        const columnCount = Math.ceil(dayCount / groupDays);
        const dateOf = (index: number, pattern: string) => formatDate(start + index * DAY_MS, pattern, this._locale, 'UTC');
        const labels: string[] = [];
        const titles: string[] = [];
        for (let column = 0; column < columnCount; column++) {
            const last = dayCount - 1 - (columnCount - 1 - column) * groupDays;
            labels.push(dateOf(last, dayCount > 366 ? 'MM/yyyy' : 'dd/MM'));
            titles.push(groupDays === 1 ? dateOf(last, 'dd/MM/yyyy') : `${dateOf(Math.max(0, last - groupDays + 1), 'dd/MM/yyyy')} - ${dateOf(last, 'dd/MM/yyyy')}`);
        }
        const isRequest = this.chartMode === DASHBOARD_CHART_MODE.REQUEST;
        const series = isRequest
            ? activity.requests.map((item, index) => ({ kind: item.kind, label: item.kindName, color: DASHBOARD_REQUEST_COLORS[index] }))
            : [{ kind: null, label: 'Hồ sơ vào kho', color: '--app-accent' }];
        const days = isRequest ? activity.requestDays : activity.receivedDays;
        return {
            labels,
            titles,
            series: series.map(({ kind, label, color }) => {
                const data = new Array<number>(columnCount).fill(0);
                for (const day of days) {
                    if (kind !== null && day.kind !== kind) continue;
                    const index = Math.round((Date.parse(`${day.date.slice(0, 10)}T00:00:00Z`) - start) / DAY_MS);
                    data[columnCount - 1 - Math.floor((dayCount - 1 - index) / groupDays)] += day.count;
                }
                return { label, color, data };
            }),
        };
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

    private toActivityRows(): ActivityRow[] {
        const { summary, activity } = this;
        return [
            {
                label: 'Sao lưu trong kỳ',
                value: activity ? `${this.toNumber(activity.backupPassedCount)} đạt · ${this.toNumber(activity.backupNotPassedCount)} không đạt` : '—',
            },
            {
                label: 'Kiểm toàn vẹn trong kỳ',
                value: activity ? `${this.toNumber(activity.integrityRunCount)} lượt · ${this.toNumber(activity.integrityErrorRunCount)} có lỗi` : '—',
            },
            {
                label: 'Chữ ký sắp hết hạn bảo vệ',
                value: !activity ? '—' : activity.signatureExpiringCount === null ? 'Chưa kiểm trong kỳ' : this.toNumber(activity.signatureExpiringCount),
            },
            {
                label: 'Hồ sơ xem xét hủy / đã hủy',
                value: summary ? `${this.toNumber(summary.disposalReviewCount)} / ${this.toNumber(summary.destroyedCount)}` : '—',
            },
        ];
    }
}
