import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { BaseComponent, CellViewTypes, DataTable, IColumn, ITableEvent, PageHeader, SharedImports, StatusBadge, TableEventTypes, Utils } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { PaginatorState } from 'primeng/paginator';
import { ProgressBarModule } from 'primeng/progressbar';
import { TabsModule } from 'primeng/tabs';
import { filter, finalize, Subscription, timer } from 'rxjs';
import { RealtimeService } from '@/core/realtime/realtime.service';
import { IBackgroundTaskUpdatedEvent } from '@/models/background-task.model';
import { ISearchIndexError, ISearchIndexStatus } from '@/models/search-index.model';
import { SearchIndexService } from '@/services/search-index.service';
import { ARCHIVE_DOSSIER_URL } from '@/shared/constants/archive.constants';
import { BACKGROUND_TASK_KIND, BACKGROUND_TASK_STATUS } from '@/shared/constants/background-task.constants';
import { REALTIME_EVENT } from '@/shared/constants/realtime.constants';
import { SEARCH_INDEX_ERROR_PAGE_SIZE, SEARCH_INDEX_POLL_MS, SEARCH_INDEX_STATE, SEARCH_INDEX_STATES, SEARCH_INDEX_TAB } from '@/shared/constants/search-index.constants';
import { SearchIndexPagesComponent } from './search-index-pages.component';
import { RETRY_ACTION, SearchIndexRetryCellComponent } from './search-index-retry-cell.component';

type ErrorRow = ISearchIndexError & { fileCodeText: string; lastAttemptText: string };

// Tình trạng chỉ mục tìm toàn văn, hồ sơ chưa đưa lên được và nút dựng lại. Tiến độ dựng lại theo SignalR, các số liệu hỏi lại định kỳ
// khi còn việc đang chờ
@Component({
    selector: 'app-search-index',
    imports: [SharedImports, PageHeader, DataTable, StatusBadge, ProgressBarModule, TabsModule, SearchIndexPagesComponent],
    templateUrl: './search-index.component.html',
})
export class SearchIndexComponent extends BaseComponent {
    private readonly _searchIndexService = inject(SearchIndexService);
    private readonly _realtimeService = inject(RealtimeService);
    private readonly _destroyRef = inject(DestroyRef);
    private _statusSubscription?: Subscription;
    private _errorSubscription?: Subscription;
    private _pollSubscription?: Subscription;

    readonly breadcrumbs: MenuItem[] = [{ label: 'Quản trị' }, { label: 'Chỉ mục tìm kiếm' }];
    readonly states = SEARCH_INDEX_STATES;
    readonly tabs = SEARCH_INDEX_TAB;
    readonly taskStatus = BACKGROUND_TASK_STATUS;
    readonly columns: IColumn<ErrorRow>[] = [
        { header: 'Hồ sơ lỗi', field: 'fileCodeText', clickable: true, cellStyle: 'white-space: nowrap' },
        { header: 'Lý do', field: 'errorMessage', cellStyle: 'min-width: 240px' },
        { header: 'Số lần thử', field: 'attempts', headerContainerStyle: 'width: 110px' },
        { header: 'Lần gần nhất', field: 'lastAttemptText', cellStyle: 'white-space: nowrap', headerContainerStyle: 'width: 170px' },
        {
            header: '',
            key: 'retry',
            cellViewType: CellViewTypes.CUSTOM_COMP,
            customComponent: SearchIndexRetryCellComponent,
            headerContainerStyle: 'width: 110px',
        },
    ];

    activeTab: string | number | undefined = SEARCH_INDEX_TAB.PAGES;
    status: ISearchIndexStatus | null = null;
    cards: { label: string; count: number | null }[] = [];
    isRebuilding = false;
    canRebuild = false;
    starting = false;
    errors: ErrorRow[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = SEARCH_INDEX_ERROR_PAGE_SIZE;
    override totalRecords = 0;

    override ngOnInit(): void {
        this._realtimeService
            .on<IBackgroundTaskUpdatedEvent>(REALTIME_EVENT.BACKGROUND_TASK_UPDATED)
            .pipe(
                filter((event) => event.kind === BACKGROUND_TASK_KIND.SEARCH_REBUILD),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((event) => {
                const rebuild = this.status?.rebuild;
                if (rebuild?.backgroundTaskId === event.id && this.isUnfinished(event.status)) {
                    Object.assign(rebuild, { status: event.status, progress: event.progress, progressText: event.progressText });
                } else this.reload();
            });
        this.loading = true;
        this.reload();
    }

    reload() {
        this.loadStatus();
        this.loadErrors();
    }

    onPageChange(event: PaginatorState) {
        this.pageNumber = (event.page ?? 0) + 1;
        this.pageSize = event.rows ?? this.pageSize;
        this.loading = true;
        this.loadErrors();
    }

    onAction(event: ITableEvent<ErrorRow>) {
        if (!event.row) return;
        if (event.type === TableEventTypes.CELL_CLICK) this.router.navigateByUrl(`${ARCHIVE_DOSSIER_URL}/${event.row.dossierId}`);
        else if (event.type === RETRY_ACTION) this.retry(event.row.dossierId);
    }

    rebuild() {
        this.confirmAction(
            {
                header: 'Dựng lại toàn bộ',
                message: 'Nạp lại mọi hồ sơ đang lưu vào chỉ mục mới? Kho lớn có thể chạy lâu, trong lúc đó vẫn tìm kiếm bình thường.',
            },
            () => {
                this.starting = true;
                this._searchIndexService
                    .startRebuild(crypto.randomUUID())
                    .pipe(
                        finalize(() => (this.starting = false)),
                        takeUntilDestroyed(this._destroyRef),
                    )
                    .subscribe((res) => {
                        this.isResponseSucceed(res);
                        this.reload();
                    });
            },
        );
    }

    private retry(dossierId: number) {
        this._searchIndexService
            .retry(dossierId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) this.messageSuccess('Hồ sơ sẽ được thử lại trong vòng một phút');
                this.reload();
            });
    }

    // Hỏi lỗi mạng vẫn hẹn hỏi tiếp
    private loadStatus() {
        this._pollSubscription?.unsubscribe();
        this._statusSubscription?.unsubscribe();
        this._statusSubscription = this._searchIndexService
            .findStatus()
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe({
                next: (res) => {
                    if (!this.isResponseSucceed(res)) return;
                    const status = res.data;
                    this.status = status;
                    this.isRebuilding = !!status.rebuild && this.isUnfinished(status.rebuild.status);
                    this.canRebuild = status.state === SEARCH_INDEX_STATE.ACTIVE || status.state === SEARCH_INDEX_STATE.NO_INDEX;
                    this.cards = [
                        { label: 'Hồ sơ đã lập chỉ mục', count: status.dossierCount },
                        { label: 'Trang đã lập chỉ mục', count: status.pageCount },
                        { label: 'Hồ sơ đang chờ', count: status.waitingDossierCount },
                        { label: 'Trang chờ OCR', count: status.ocrPageCount },
                    ];
                    this.pollIfPending();
                },
                error: () => this.pollIfPending(),
            });
    }

    private loadErrors() {
        this._errorSubscription?.unsubscribe();
        this._errorSubscription = this._searchIndexService
            .findErrorPaging({ pageNumber: this.pageNumber, pageSize: this.pageSize })
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe({
                next: (res) => {
                    this.loading = false;
                    if (!this.isResponseSucceed(res)) return;
                    this.errors = res.data.items.map((item) => ({
                        ...item,
                        fileCodeText: item.fileCode ?? `#${item.dossierId}`,
                        lastAttemptText: item.lastAttemptDate ? Utils.formatDateView(item.lastAttemptDate, 'DD/MM/YYYY HH:mm') : 'Đang chờ thử lại',
                    }));
                    this.totalRecords = res.data.totalItems;
                },
                error: () => (this.loading = false),
            });
    }

    private pollIfPending() {
        if (!this.isRebuilding && !this.status?.waitingDossierCount) return;
        this._pollSubscription = timer(SEARCH_INDEX_POLL_MS)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.reload());
    }

    private isUnfinished(status: number) {
        return status !== BACKGROUND_TASK_STATUS.SUCCEEDED && status !== BACKGROUND_TASK_STATUS.FAILED;
    }
}
