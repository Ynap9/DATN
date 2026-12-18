import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { AppSelectComponent, BaseComponent, CellViewTypes, DataTable, IColumn, ITableBadge, ITableEvent, PageHeader, SharedImports, StatusBadge, TableEventTypes, Utils } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { PaginatorState } from 'primeng/paginator';
import { ProgressBarModule } from 'primeng/progressbar';
import { filter, finalize, merge, switchMap } from 'rxjs';
import { RealtimeService } from '@/core/realtime/realtime.service';
import { IBackgroundTaskUpdatedEvent } from '@/models/background-task.model';
import { IIntegrityCheckError, IIntegrityCheckRunDetail } from '@/models/integrity-check.model';
import { BackgroundTaskService } from '@/services/background-task.service';
import { IntegrityCheckService } from '@/services/integrity-check.service';
import { SharedService } from '@/services/shared.service';
import { ARCHIVE_DOSSIER_URL, ARCHIVE_INTEGRITY_URL, findBadge } from '@/shared/constants/archive.constants';
import { BACKGROUND_TASK_STATUS } from '@/shared/constants/background-task.constants';
import { INTEGRITY_ERROR_KINDS, INTEGRITY_FIX_STATUS, INTEGRITY_FIX_STATUSES, INTEGRITY_RUN_STATUS, INTEGRITY_RUN_STATUSES } from '@/shared/constants/integrity-check.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { REALTIME_EVENT } from '@/shared/constants/realtime.constants';
import { pollWhileDisconnected } from '@/shared/utils/realtime-poll';
import { IntegrityFixDialogComponent } from '../integrity-fix-dialog/integrity-fix-dialog.component';
import { IntegrityReportDialogComponent } from '../integrity-report-dialog/integrity-report-dialog.component';

const ERROR_ACTIONS = {
    FIX: 'fix',
    OPEN_DOSSIER: 'open-dossier',
} as const;

const SHORT_DATE_TIME_FORMAT = 'DD/MM HH:mm';

type ErrorRow = IIntegrityCheckError & { detailText: string };

// Một đợt kiểm: thời gian, thiết bị, số liệu; bảng lỗi (tên tệp, địa chỉ lưu trữ — Đ29.4đ) lọc theo loại / trạng thái xử lý;
// đánh dấu Đã khắc phục (Đ29.4g); biên bản PL7_01 khi đợt Hoàn thành. Đợt Đang kiểm hiện tiến độ tác vụ nền
@Component({
    selector: 'app-integrity-run-detail',
    imports: [SharedImports, PageHeader, StatusBadge, DataTable, AppSelectComponent, ProgressBarModule],
    templateUrl: './integrity-run-detail.component.html',
})
export class IntegrityRunDetailComponent extends BaseComponent {
    private readonly _integrityCheckService = inject(IntegrityCheckService);
    private readonly _backgroundTaskService = inject(BackgroundTaskService);
    private readonly _sharedService = inject(SharedService);
    private readonly _realtimeService = inject(RealtimeService);
    private readonly _realtimeStatus$ = toObservable(this._realtimeService.status);
    private readonly _destroyRef = inject(DestroyRef);

    readonly runId = Number(this._activatedRoute.snapshot.paramMap.get('id'));
    readonly canUpdate = this._sharedService.isGranted(PermissionConstants.FUNCTION_INTEGRITY_UPDATE);
    readonly kindOptions = [{ value: null, label: 'Mọi loại lỗi' }, ...INTEGRITY_ERROR_KINDS];
    readonly fixStatusOptions = [{ value: null, label: 'Mọi trạng thái xử lý' }, ...INTEGRITY_FIX_STATUSES];
    readonly runStatus = INTEGRITY_RUN_STATUS;
    readonly columns: IColumn<ErrorRow>[] = [
        { header: 'Loại lỗi', field: 'kind', cellViewType: CellViewTypes.BADGE, badge: (row) => findBadge(INTEGRITY_ERROR_KINDS, row.kind) },
        { header: 'Hồ sơ', field: 'fileCode', clickable: true, cellStyle: 'white-space: nowrap' },
        { header: 'Tệp', field: 'fileName' },
        { header: 'Địa chỉ lưu trữ / chi tiết', field: 'detailText', cellStyle: 'min-width: 280px; word-break: break-all' },
        { header: 'Xử lý', field: 'fixStatus', cellViewType: CellViewTypes.BADGE, badge: (row) => findBadge(INTEGRITY_FIX_STATUSES, row.fixStatus) },
        {
            header: 'Thao tác',
            cellViewType: CellViewTypes.ACTIONS,
            headerContainerStyle: 'width: 110px; text-align: center',
            actions: [
                { type: ERROR_ACTIONS.OPEN_DOSSIER, label: 'Mở hồ sơ', icon: 'pi pi-external-link' },
                ...(this.canUpdate
                    ? [{ type: ERROR_ACTIONS.FIX, label: 'Đã khắc phục', icon: 'pi pi-check', visible: (row: ErrorRow) => row.fixStatus === INTEGRITY_FIX_STATUS.PENDING }]
                    : []),
            ],
        },
    ];

    run: IIntegrityCheckRunDetail | null = null;
    breadcrumbs: MenuItem[] = [{ label: 'Tài liệu lưu trữ' }, { label: 'Kiểm tra tài liệu', routerLink: ARCHIVE_INTEGRITY_URL }];
    statusBadge: ITableBadge | null = null;
    timeText = '';
    taskPercent = 0;
    taskText: string | null = null;

    kind = new FormControl<number | null>(null);
    fixStatus = new FormControl<number | null>(null);
    errors: ErrorRow[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = 25;
    override totalRecords = 0;

    override ngOnInit(): void {
        merge(this.kind.valueChanges, this.fixStatus.valueChanges)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.searchErrors());
        this.loadRun();
        this.searchErrors();
    }

    loadRun() {
        this._integrityCheckService
            .findRun(this.runId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) {
                    this.router.navigateByUrl(ARCHIVE_INTEGRITY_URL);
                    return;
                }
                const wasRunning = this.run?.status === INTEGRITY_RUN_STATUS.RUNNING;
                this.run = res.data;
                this.breadcrumbs = [...this.breadcrumbs.slice(0, 2), { label: `${res.data.fondsCode} · ${res.data.year}` }];
                this.statusBadge = findBadge(INTEGRITY_RUN_STATUSES, res.data.status);
                this.timeText = res.data.finishedDate
                    ? `${Utils.formatDateView(res.data.startedDate, SHORT_DATE_TIME_FORMAT)} – ${Utils.formatDateView(res.data.finishedDate, SHORT_DATE_TIME_FORMAT)}`
                    : Utils.formatDateView(res.data.startedDate, SHORT_DATE_TIME_FORMAT);
                if (res.data.status === INTEGRITY_RUN_STATUS.RUNNING && res.data.backgroundTaskId && !wasRunning) this.watchTask(res.data.backgroundTaskId);
                // Vừa chạy xong thì tải lại bảng lỗi
                if (wasRunning && res.data.status !== INTEGRITY_RUN_STATUS.RUNNING) this.searchErrors();
            });
    }

    loadErrors() {
        this.loading = true;
        this._integrityCheckService
            .findRunErrors(this.runId, {
                pageNumber: this.pageNumber,
                pageSize: this.pageSize,
                ...(this.kind.value ? { kind: this.kind.value } : {}),
                ...(this.fixStatus.value ? { fixStatus: this.fixStatus.value } : {}),
            })
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                // Lỗi tệp hiện địa chỉ lưu trữ; lỗi dữ liệu chủ của hồ sơ không có tệp nên hiện câu lỗi
                this.errors = res.data.items.map((error) => ({ ...error, detailText: error.objectKey ? `${error.objectKey} — ${error.message}` : error.message }));
                this.totalRecords = res.data.totalItems;
            });
    }

    searchErrors() {
        this.pageNumber = this.START_PAGE_NUMBER;
        this.loadErrors();
    }

    onPageChange(event: PaginatorState) {
        this.pageNumber = (event.page ?? 0) + 1;
        this.pageSize = event.rows ?? this.pageSize;
        this.loadErrors();
    }

    onAction(event: ITableEvent<ErrorRow>) {
        const error = event.row;
        if (!error) return;
        if (event.type === ERROR_ACTIONS.OPEN_DOSSIER || (event.type === TableEventTypes.CELL_CLICK && event.field === 'fileCode')) {
            this.router.navigate([ARCHIVE_DOSSIER_URL, error.dossierId]);
        } else if (event.type === ERROR_ACTIONS.FIX) {
            this._dialogService
                .open(IntegrityFixDialogComponent, { header: 'Đánh dấu đã khắc phục', width: '36rem', modal: true, closable: true, data: { error } })
                ?.onClose.subscribe((fixed) => {
                    if (!fixed) return;
                    this.loadRun();
                    this.loadErrors();
                });
        }
    }

    openReport() {
        const run = this.run;
        if (!run) return;
        this._dialogService
            .open(IntegrityReportDialogComponent, { header: 'Biên bản kiểm tra', width: '40rem', modal: true, closable: true, data: { run, canUpdate: this.canUpdate } })
            ?.onClose.subscribe((saved) => saved && this.loadRun());
    }

    // Theo dõi tác vụ qua SignalR; mất kết nối thì hỏi lại REST định kỳ; tác vụ xong thì tải lại đợt
    private watchTask(taskId: number) {
        const pushed$ = this._realtimeService.on<IBackgroundTaskUpdatedEvent>(REALTIME_EVENT.BACKGROUND_TASK_UPDATED).pipe(filter((event) => event.id === taskId));
        const polled$ = pollWhileDisconnected(this._realtimeStatus$).pipe(switchMap(() => this._backgroundTaskService.findById(taskId)));
        const subscription = merge(pushed$, polled$)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((value) => {
                const task = 'data' in value ? (this.isResponseSucceed(value, false) ? value.data : null) : value;
                if (!task) return;
                this.taskPercent = task.progress;
                this.taskText = task.progressText;
                if (task.status === BACKGROUND_TASK_STATUS.SUCCEEDED || task.status === BACKGROUND_TASK_STATUS.FAILED) {
                    subscription.unsubscribe();
                    this.loadRun();
                }
            });
    }
}
