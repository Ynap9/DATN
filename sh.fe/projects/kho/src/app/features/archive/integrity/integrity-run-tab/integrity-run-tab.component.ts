import { Component, DestroyRef, effect, inject, input, output, untracked } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { BaseComponent, CellViewTypes, DataTable, IColumn, ITableEvent, SharedImports, TableEventTypes, Utils } from '@app/ui';
import { PaginatorState } from 'primeng/paginator';
import { filter, finalize } from 'rxjs';
import { RealtimeService } from '@/core/realtime/realtime.service';
import { IBackgroundTaskUpdatedEvent } from '@/models/background-task.model';
import { IIntegrityCheckRun } from '@/models/integrity-check.model';
import { IntegrityCheckService } from '@/services/integrity-check.service';
import { SharedService } from '@/services/shared.service';
import { archiveIntegrityRunUrl, findBadge } from '@/shared/constants/archive.constants';
import { BACKGROUND_TASK_STATUS } from '@/shared/constants/background-task.constants';
import { INTEGRITY_RUN_STATUS, INTEGRITY_RUN_STATUSES } from '@/shared/constants/integrity-check.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { REALTIME_EVENT } from '@/shared/constants/realtime.constants';
import { pollWhileDisconnected } from '@/shared/utils/realtime-poll';
import { IntegrityStartDialogComponent } from '../integrity-start-dialog/integrity-start-dialog.component';

type RunRow = IIntegrityCheckRun & { timeText: string; resultText: string };

const RIGHT = 'text-align: right';
const DATE_TIME_FORMAT = 'DD/MM/YYYY HH:mm';

// Các đợt kiểm, mới → cũ. Đợt Đang kiểm cập nhật tiến độ qua SignalR (mất kết nối thì tải lại định kỳ); bấm dòng mở màn đợt kiểm
@Component({
    selector: 'app-integrity-run-tab',
    imports: [SharedImports, DataTable],
    template: `
        <div class="mb-4 flex flex-wrap items-center gap-3">
            <span class="text-sm text-muted-color">Mỗi đợt tính lại SHA-256 toàn bộ tệp và kiểm dữ liệu chủ của một phông trong kế hoạch</span>
            @if (canUpdate) {
                <p-button class="ml-auto" icon="pi pi-play" label="Kiểm phông…" (onClick)="openStart()" />
            }
        </div>
        <app-data-table [columns]="columns" [data]="rows" [loading]="loading" [pageNumber]="pageNumber" [pageSize]="pageSize" [total]="totalRecords"
            (pageChange)="onPageChange($event)" (action)="onAction($event)" />
    `,
})
export class IntegrityRunTabComponent extends BaseComponent {
    private readonly _integrityCheckService = inject(IntegrityCheckService);
    private readonly _sharedService = inject(SharedService);
    private readonly _realtimeService = inject(RealtimeService);
    private readonly _realtimeStatus$ = toObservable(this._realtimeService.status);
    private readonly _destroyRef = inject(DestroyRef);

    active = input(false);
    totalChange = output<number>();

    readonly canUpdate = this._sharedService.isGranted(PermissionConstants.FUNCTION_INTEGRITY_UPDATE);
    readonly columns: IColumn<RunRow>[] = [
        { header: 'Năm', field: 'year', headerContainerStyle: 'width: 80px' },
        { header: 'Mã phông', field: 'fondsCode', clickable: true, cellStyle: 'font-weight: 600; white-space: nowrap' },
        { header: 'Tên phông', field: 'fondsName' },
        { header: 'Thời gian', field: 'timeText', cellStyle: 'white-space: nowrap' },
        { header: 'Thiết bị', field: 'device' },
        { header: 'Kết quả', field: 'resultText', cellStyle: 'white-space: nowrap' },
        { header: 'Lỗi', field: 'errorCount', headerContainerStyle: RIGHT, cellStyle: RIGHT },
        { header: 'Trạng thái', field: 'status', cellViewType: CellViewTypes.BADGE, badge: (row) => findBadge(INTEGRITY_RUN_STATUSES, row.status) },
        { header: 'Người kiểm', field: 'createdByName' },
    ];

    rows: RunRow[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = 25;
    override totalRecords = 0;

    private _wasActive: boolean | null = null;

    constructor() {
        super();
        // Lần đầu tải ở ngOnInit (để tab hiện số đợt); sau đó mỗi lần chuyển sang tab thì tải lại để thấy đợt vừa chạy xong
        effect(() => {
            const active = this.active();
            if (active && this._wasActive === false) untracked(() => this.load());
            this._wasActive = active;
        });
    }

    override ngOnInit(): void {
        this._realtimeService
            .on<IBackgroundTaskUpdatedEvent>(REALTIME_EVENT.BACKGROUND_TASK_UPDATED)
            .pipe(
                filter((event) => this.rows.some((row) => row.backgroundTaskId === event.id)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((event) => {
                if (event.status === BACKGROUND_TASK_STATUS.SUCCEEDED || event.status === BACKGROUND_TASK_STATUS.FAILED) {
                    this.load();
                    return;
                }
                const resultText = event.progressText ? `${event.progress}% · ${event.progressText}` : `${event.progress}%`;
                this.rows = this.rows.map((row) => (row.backgroundTaskId === event.id ? { ...row, resultText } : row));
            });
        pollWhileDisconnected(this._realtimeStatus$)
            .pipe(
                filter(() => this.rows.some((row) => row.status === INTEGRITY_RUN_STATUS.RUNNING)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe(() => this.load());
        this.load();
    }

    load() {
        this.loading = true;
        this._integrityCheckService
            .findRunPaging({ pageNumber: this.pageNumber, pageSize: this.pageSize })
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.rows = res.data.items.map((run) => ({
                    ...run,
                    timeText: run.finishedDate
                        ? `${Utils.formatDateView(run.startedDate, DATE_TIME_FORMAT)} – ${Utils.formatDateView(run.finishedDate, DATE_TIME_FORMAT)}`
                        : Utils.formatDateView(run.startedDate, DATE_TIME_FORMAT),
                    resultText: `${run.dossierCount} hồ sơ · ${run.documentCount} văn bản`,
                }));
                this.totalRecords = res.data.totalItems;
                this.totalChange.emit(res.data.totalItems);
            });
    }

    onPageChange(event: PaginatorState) {
        this.pageNumber = (event.page ?? 0) + 1;
        this.pageSize = event.rows ?? this.pageSize;
        this.load();
    }

    onAction(event: ITableEvent<RunRow>) {
        if (event.type === TableEventTypes.CELL_CLICK && event.row) this.router.navigateByUrl(archiveIntegrityRunUrl(event.row.id));
    }

    openStart() {
        this._dialogService
            .open(IntegrityStartDialogComponent, { header: 'Kiểm phông', width: '36rem', modal: true, closable: true })
            ?.onClose.subscribe((runId?: number) => runId && this.router.navigateByUrl(archiveIntegrityRunUrl(runId)));
    }
}
