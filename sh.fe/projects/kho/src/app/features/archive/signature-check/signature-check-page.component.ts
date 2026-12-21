import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import {
    AppSelectComponent,
    BaseComponent,
    CellViewTypes,
    DataTable,
    IColumn,
    ITableEvent,
    PageHeader,
    SharedImports,
    TableEventTypes,
} from '@app/ui';
import moment from 'moment';
import { MenuItem } from 'primeng/api';
import { PaginatorState } from 'primeng/paginator';
import { MultiSelectModule } from 'primeng/multiselect';
import { ProgressBarModule } from 'primeng/progressbar';
import { debounceTime, distinctUntilChanged, finalize, merge, Subscription, timer } from 'rxjs';
import {
    IArchiveSignatureCheckItem,
    IArchiveSignatureCheckRun,
    IFindPagingArchiveSignatureCheckItem,
} from '@/models/archive-signature-check.model';
import { ArchiveDossierService } from '@/services/archive-dossier.service';
import { ArchiveSignatureCheckService } from '@/services/archive-signature-check.service';
import { SharedService } from '@/services/shared.service';
import { openBackgroundTaskDetail } from '@/shared/components/background-task-detail-dialog/background-task-detail-dialog.component';
import { openPdfDialog } from '@/shared/components/pdf-dialog/pdf-dialog.component';
import {
    ARCHIVE_SIGNATURE_LOCK_REASONS,
    ARCHIVE_SIGNATURE_MAX_TIMESTAMP,
    ARCHIVE_SIGNATURE_PAGE_SIZE,
    ARCHIVE_SIGNATURE_POLL_MS,
    ARCHIVE_SIGNATURE_STATUS,
    ARCHIVE_SIGNATURE_STATUSES,
    ARCHIVE_SIGNATURE_WARNING_STATUSES,
} from '@/shared/constants/archive-signature-check.constants';
import { archiveDocumentEditUrl } from '@/shared/constants/archive.constants';
import { BACKGROUND_TASK_STATUS } from '@/shared/constants/background-task.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { CertificateCellComponent, ICertificateCell } from './certificate-cell.component';
import { PdfCellComponent, VIEW_PDF_ACTION } from './pdf-cell.component';
import { SignatureStatusCellComponent } from './signature-status-cell.component';

const NOWRAP = 'white-space: nowrap';
const DATE_TIME_FORMAT = 'DD/MM/YYYY HH:mm';

type ItemRow = IArchiveSignatureCheckItem & { serialCell: ICertificateCell; expiryCell: ICertificateCell };

// Kiểm chữ ký định kỳ (NĐ 113 Đ16.6): số liệu lượt đã xong gần nhất, bảng từng chữ ký, chọn văn bản để gia hạn dấu thời gian lưu trữ.
// Lượt mới đang chạy thì hiện tiến độ, bảng vẫn là lượt cũ tới khi lượt mới xong
@Component({
    selector: 'app-signature-check-page',
    imports: [SharedImports, PageHeader, DataTable, AppSelectComponent, MultiSelectModule, ProgressBarModule],
    templateUrl: './signature-check-page.component.html',
})
export class SignatureCheckPageComponent extends BaseComponent {
    private readonly _signatureCheckService = inject(ArchiveSignatureCheckService);
    private readonly _archiveDossierService = inject(ArchiveDossierService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);
    private _loadSubscription?: Subscription;
    private _pollSubscription?: Subscription;

    readonly breadcrumbs: MenuItem[] = [{ label: 'Bảo quản' }, { label: 'Kiểm chữ ký định kỳ' }];
    readonly canUpdate = this._sharedService.isGranted(PermissionConstants.FUNCTION_SIGNATURE_CHECK_UPDATE);
    readonly statuses = ARCHIVE_SIGNATURE_STATUSES;
    readonly columns: IColumn<ItemRow>[] = [
        { header: 'Mã văn bản', field: 'docId', clickable: true, cellStyle: NOWRAP },
        { header: 'Trích yếu', field: 'subject', cellStyle: 'min-width: 240px' },
        { header: 'Người ký', field: 'signerName' },
        {
            header: 'Số hiệu chứng thư',
            field: 'serialCell',
            cellViewType: CellViewTypes.CUSTOM_COMP,
            customComponent: CertificateCellComponent,
            cellStyle: NOWRAP,
        },
        {
            header: 'Hạn chứng thư',
            field: 'expiryCell',
            cellViewType: CellViewTypes.CUSTOM_COMP,
            customComponent: CertificateCellComponent,
            cellStyle: NOWRAP,
        },
        { header: 'Trạng thái', field: 'status', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: SignatureStatusCellComponent },
        {
            header: '',
            key: 'pdf',
            cellViewType: CellViewTypes.CUSTOM_COMP,
            customComponent: PdfCellComponent,
            headerContainerStyle: 'width: 56px',
        },
    ];

    run: IArchiveSignatureCheckRun | null = null;
    running: IArchiveSignatureCheckRun | null = null;
    failed: IArchiveSignatureCheckRun | null = null;
    cards: { value: number; label: string; colorClass: string; count: number }[] = [];
    timeText = '';
    loaded = false;
    starting = false;
    renewing = false;

    status = new FormControl<number[] | null>([...ARCHIVE_SIGNATURE_WARNING_STATUSES]);
    fondsId = new FormControl<number | null>(null);
    keyword = new FormControl('', { nonNullable: true });
    fondsOptions: { value: number; label: string }[] = [];

    rows: ItemRow[] = [];
    selection: ItemRow[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = ARCHIVE_SIGNATURE_PAGE_SIZE;
    override totalRecords = 0;

    // Dòng không gia hạn được: đang ở lô ký, hồ sơ rời kho, trạng thái không cần / không khắc phục được, hoặc đã gia hạn
    readonly lockReason = (row: ItemRow): string | null => {
        if (row.openBatch) return `Đang ở lô ký #${row.openBatch.signingBatchId}: ký xong, hủy hoặc xóa lô đó trước`;
        if (!row.isArchived) return 'Hồ sơ của văn bản không còn ở trạng thái Đang lưu';
        if (ARCHIVE_SIGNATURE_LOCK_REASONS[row.status]) return ARCHIVE_SIGNATURE_LOCK_REASONS[row.status];
        return row.signedDate ? 'Tệp đã được gia hạn hoặc ký lại sau lượt kiểm này, chờ lượt kiểm sau' : null;
    };

    // Một văn bản nhiều chữ ký thì nhiều dòng, gia hạn chỉ tính một
    get selectedDocumentIds() {
        return [...new Set(this.selection.map((row) => row.documentId))];
    }

    override ngOnInit(): void {
        merge(
            this.status.valueChanges,
            this.fondsId.valueChanges,
            this.keyword.valueChanges.pipe(debounceTime(400), distinctUntilChanged()),
        )
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.search());
        this._archiveDossierService
            .findTree()
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res))
                    this.fondsOptions = res.data.fonds.map((fonds) => ({ value: fonds.id, label: `${fonds.code} · ${fonds.name}` }));
            });
        this.loadLatest();
    }

    // Lượt gần nhất chưa xong thì hẹn hỏi lại, lần hỏi lỗi mạng vẫn hẹn tiếp; xong hoặc lỗi thì hiện số liệu lượt đã xong gần nhất
    loadLatest() {
        this._pollSubscription?.unsubscribe();
        this._signatureCheckService
            .findLatestRun()
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe({
                next: (res) => {
                    if (!this.isResponseSucceed(res)) return;
                    const latest = res.data;
                    const isDone = latest?.status === BACKGROUND_TASK_STATUS.SUCCEEDED;
                    this.failed = latest?.status === BACKGROUND_TASK_STATUS.FAILED ? latest : null;
                    this.running = latest && !isDone && !this.failed ? latest : null;
                    this.pollIfRunning();
                    if (isDone) this.showRun(latest);
                    else if (latest && !this.run) this.loadLastDone();
                    else this.loaded = true;
                },
                error: () => this.pollIfRunning(),
            });
    }

    load() {
        if (!this.run) return;
        this._loadSubscription?.unsubscribe();
        this.loading = true;
        this._loadSubscription = this._signatureCheckService
            .findItemPaging(this.run.backgroundTaskId, this.query())
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.rows = res.data.items.map((item) => ({
                    ...item,
                    serialCell: this.serialCell(item),
                    expiryCell: this.expiryCell(item),
                }));
                this.totalRecords = res.data.totalItems;
                // Dòng đã chọn nay bị khoá (vừa vào lô của người khác) thì bỏ chọn, không thì ô khoá không bỏ tick được
                const lockedIds = new Set(this.rows.filter((row) => this.lockReason(row)).map((row) => row.id));
                this.selection = this.selection.filter((row) => !lockedIds.has(row.id));
            });
    }

    // Đổi bộ lọc thì bỏ chọn: không gia hạn dòng đang không thấy trên bảng
    search() {
        this.pageNumber = this.START_PAGE_NUMBER;
        this.selection = [];
        this.load();
    }

    onPageChange(event: PaginatorState) {
        this.pageNumber = (event.page ?? 0) + 1;
        this.pageSize = event.rows ?? this.pageSize;
        this.load();
    }

    onAction(event: ITableEvent<ItemRow>) {
        if (!event.row) return;
        if (event.type === TableEventTypes.CELL_CLICK) this.router.navigateByUrl(archiveDocumentEditUrl(event.row.documentId));
        else if (event.type === VIEW_PDF_ACTION)
            openPdfDialog(this._dialogService, event.row.docId, this._archiveDossierService.findDocumentFileUrl(event.row.documentId));
    }

    start() {
        this.confirmAction(
            { header: 'Kiểm ngay', message: 'Kiểm chữ ký của mọi văn bản thuộc hồ sơ Đang lưu? Kho lớn có thể chạy nhiều giờ.' },
            () => {
                this.starting = true;
                this._signatureCheckService
                    .start(crypto.randomUUID())
                    .pipe(
                        finalize(() => (this.starting = false)),
                        takeUntilDestroyed(this._destroyRef),
                    )
                    .subscribe((res) => {
                        this.isResponseSucceed(res);
                        this.loadLatest();
                    });
            },
        );
    }

    // Không ký đè: nối bằng chứng và một dấu thời gian lưu trữ vào tệp, bản cũ giữ ở lịch sử phiên bản. Chạy nền, mở chi tiết tác vụ để theo dõi
    renew() {
        const documentIds = this.selectedDocumentIds;
        if (documentIds.length > ARCHIVE_SIGNATURE_MAX_TIMESTAMP) {
            this.messageWarning(`Mỗi lần gia hạn tối đa ${ARCHIVE_SIGNATURE_MAX_TIMESTAMP} văn bản`);
            return;
        }
        this.confirmAction(
            {
                header: 'Gia hạn dấu thời gian lưu trữ',
                message: `Đóng dấu thời gian lưu trữ cho ${documentIds.length} văn bản? Chữ ký cũ giữ nguyên, tệp trước khi gia hạn được giữ ở lịch sử phiên bản.`,
            },
            () => {
                this.renewing = true;
                this._signatureCheckService
                    .startArchiveTimestamp({ requestId: crypto.randomUUID(), documentIds })
                    .pipe(
                        finalize(() => (this.renewing = false)),
                        takeUntilDestroyed(this._destroyRef),
                    )
                    .subscribe((res) => {
                        if (this.isResponseSucceed(res)) {
                            this.selection = [];
                            openBackgroundTaskDetail(this._dialogService, res.data);
                        }
                        this.load();
                    });
            },
        );
    }

    private pollIfRunning() {
        if (!this.running) return;
        this._pollSubscription = timer(ARCHIVE_SIGNATURE_POLL_MS)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.loadLatest());
    }

    private loadLastDone() {
        this._signatureCheckService
            .findLatestRun(true)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                if (res.data) this.showRun(res.data);
                else this.loaded = true;
            });
    }

    private showRun(run: IArchiveSignatureCheckRun) {
        this.run = run;
        this.loaded = true;
        this.cards = ARCHIVE_SIGNATURE_STATUSES.map((status) => {
            const count = run.counts.find((item) => item.status === status.value)?.count ?? 0;
            return { value: status.value, label: status.label, count, colorClass: count ? status.colorClass : '' };
        });
        const started = moment(run.startedDate ?? run.createdDate);
        const finished = moment(run.finishedDate);
        this.timeText = `${started.format(DATE_TIME_FORMAT)} – ${finished.format(started.isSame(finished, 'day') ? 'HH:mm' : DATE_TIME_FORMAT)}`;
        this.search();
    }

    // Số hiệu dài: hiện 3 byte đầu, rê chuột thấy đủ
    private serialCell(item: IArchiveSignatureCheckItem): ICertificateCell {
        const bytes = (item.serialNumber ?? '').match(/.{1,2}/g) ?? [];
        return { text: bytes.length > 3 ? `${bytes.slice(0, 3).join(' ')} …` : bytes.join(' '), tooltip: item.serialNumber ?? undefined };
    }

    private expiryCell(item: IArchiveSignatureCheckItem): ICertificateCell {
        if (!item.certificateNotAfterUtc) return { text: '' };
        const expiry = moment.utc(item.certificateNotAfterUtc).local();
        const isExpired = expiry.isBefore(item.checkedDate);
        return {
            text: expiry.format('DD/MM/YYYY'),
            class: isExpired
                ? 'text-[var(--app-red)]'
                : item.status === ARCHIVE_SIGNATURE_STATUS.EXPIRING
                  ? 'text-[var(--app-amber)]'
                  : undefined,
        };
    }

    private query(): IFindPagingArchiveSignatureCheckItem {
        const query: IFindPagingArchiveSignatureCheckItem = { pageNumber: this.pageNumber, pageSize: this.pageSize };
        if (this.status.value?.length) query.status = this.status.value;
        if (this.fondsId.value) query.fondsId = this.fondsId.value;
        if (this.keyword.value.trim()) query.keyword = this.keyword.value.trim();
        return query;
    }
}
