import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { AppSelectComponent, BaseComponent, CellViewTypes, DataTable, IColumn, ITableEvent, PageHeader, SharedImports, Utils } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { PaginatorState } from 'primeng/paginator';
import { debounceTime, distinctUntilChanged, finalize } from 'rxjs';
import { IDisposalListItem } from '@/models/disposal-list.model';
import { DisposalListService } from '@/services/disposal-list.service';
import { SharedService } from '@/services/shared.service';
import { ARCHIVE_DOSSIER_URL } from '@/shared/constants/archive.constants';
import { DISPOSAL_LEVEL, DISPOSAL_REASON, DISPOSAL_REASONS, DISPOSAL_STATUS, DISPOSAL_STATUSES, disposalProposalUrl } from '@/shared/constants/disposal.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { DisposalExportDialogComponent } from '../disposal-export-dialog/disposal-export-dialog.component';
import { DisposalExtendDialogComponent } from '../disposal-extend-dialog/disposal-extend-dialog.component';
import { DisposalNoteDialogComponent } from '../disposal-note-dialog/disposal-note-dialog.component';
import { DisposalRetainDialogComponent } from '../disposal-retain-dialog/disposal-retain-dialog.component';
import { ProposalCreateDialogComponent } from '../proposal-create-dialog/proposal-create-dialog.component';
import { DisposalStatusCellComponent, OPEN_PROPOSAL_ACTION } from './disposal-status-cell.component';
import { DisposalTitleCellComponent } from './disposal-title-cell.component';
import { DisposalWarningCellComponent } from './disposal-warning-cell.component';

const ITEM_ACTIONS = {
    EXTEND: 'extend',
    RETAIN: 'retain',
    NOTE: 'note',
    OPEN: 'open',
} as const;

const DATE_TIME_FORMAT = 'DD/MM/YYYY HH:mm';
const NOWRAP = 'white-space: nowrap';

type ItemRow = IDisposalListItem & { levelName: string; maintenanceText: string; sizeText: string };

// Danh mục tài liệu lưu trữ số hết giá trị (TT05 Đ48): một bảng hồ sơ và tài liệu, dòng tài liệu nằm dưới hồ sơ chứa nó.
// Dòng trùng lặp chỉ chờ đề nghị huỷ; dòng hết hạn được gia hạn (đánh giá lại) hoặc giữ lại. Chọn nhiều dòng để lập đề nghị hủy;
// dòng đang ở đề nghị chưa xong thì khoá
@Component({
    selector: 'app-disposal-list',
    imports: [SharedImports, DataTable, PageHeader, AppSelectComponent],
    template: `
        <app-page-header title="Danh mục tài liệu hết giá trị" [breadcrumbs]="breadcrumbs">
            @if (canUpdate) {
                <p-button icon="pi pi-refresh" label="Quét hồ sơ hết hạn" severity="secondary" [outlined]="true" [loading]="scanning" (onClick)="scan()" />
            }
            <p-button icon="pi pi-download" label="Kết xuất danh mục" [severity]="canPropose ? 'secondary' : null" [outlined]="canPropose" (onClick)="openExport()" />
            @if (canPropose) {
                <p-button icon="pi pi-file-export" [label]="selection.length ? 'Lập đề nghị hủy (' + selection.length + ')' : 'Lập đề nghị hủy'"
                    [disabled]="!selection.length" (onClick)="openCreateProposal()" />
            }
        </app-page-header>

        <div class="mb-4 flex flex-wrap items-center gap-3">
            <app-select class="w-full sm:w-48" [formControl]="year" [options]="years" optionLabel="label" optionValue="value" (onChange)="search()" />
            <app-select class="w-full sm:w-52" placeholder="Mọi lý do" [formControl]="reason" [options]="reasons" optionLabel="label" optionValue="value"
                [showClear]="true" (onChange)="search()" />
            <app-select class="w-full sm:w-44" placeholder="Mọi trạng thái" [formControl]="status" [options]="statuses" optionLabel="label" optionValue="value"
                [showClear]="true" (onChange)="search()" />
            <input pInputText class="w-full sm:w-72" placeholder="Tìm theo mã, tiêu đề" [formControl]="keyword" />
        </div>

        <app-data-table [columns]="columns" [data]="rows" [loading]="loading" [pageNumber]="pageNumber" [pageSize]="pageSize" [total]="totalRecords"
            [rowsPerPageOptions]="[20, 50, 100]" [selectable]="canPropose" [(selection)]="selection" [selectionPageOnly]="true" [rowDisabledReason]="lockReason"
            (pageChange)="onPageChange($event)" (action)="onAction($event)" />
        @if (lastScanText) {
            <div class="mt-2 text-sm text-muted-color">Quét gần nhất {{ lastScanText }}</div>
        }
    `,
})
export class DisposalListComponent extends BaseComponent {
    private readonly _disposalListService = inject(DisposalListService);
    private readonly _sharedService = inject(SharedService);
    private readonly _router = inject(Router);
    private readonly _route = inject(ActivatedRoute);
    private readonly _destroyRef = inject(DestroyRef);

    readonly canUpdate = this._sharedService.isGranted(PermissionConstants.FUNCTION_DISPOSAL_LIST_UPDATE);
    // Lập xong mở chi tiết đề nghị nên cần cả quyền xem đề nghị
    readonly canPropose =
        this._sharedService.isGranted(PermissionConstants.FUNCTION_DISPOSAL_PROPOSE) &&
        this._sharedService.isGranted(PermissionConstants.FUNCTION_DISPOSAL_VIEW);
    readonly breadcrumbs: MenuItem[] = [{ label: 'Hủy tài liệu' }, { label: 'Danh mục hết giá trị' }];
    readonly reasons = DISPOSAL_REASONS;
    readonly statuses = DISPOSAL_STATUSES;
    readonly columns: IColumn<ItemRow>[] = [
        { header: 'Cấp', field: 'levelName', cellStyle: NOWRAP },
        { header: 'Mã lưu trữ', field: 'code', clickable: true, cellStyle: `font-weight: 600; ${NOWRAP}` },
        { header: 'Tiêu đề / trích yếu', field: 'title', cellStyle: 'min-width: 220px', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: DisposalTitleCellComponent },
        { header: 'Thời hạn', field: 'maintenanceText', cellStyle: NOWRAP },
        { header: 'Lý do huỷ', field: 'reasonText', cellStyle: 'min-width: 200px' },
        { header: '', key: 'warnings', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: DisposalWarningCellComponent },
        { header: 'Trạng thái', field: 'status', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: DisposalStatusCellComponent },
        {
            header: 'Thao tác',
            cellViewType: CellViewTypes.ACTIONS,
            headerContainerStyle: 'width: 90px; text-align: center',
            actions: [
                {
                    type: ITEM_ACTIONS.EXTEND,
                    label: 'Gia hạn',
                    icon: 'pi pi-calendar-plus',
                    visible: (row: ItemRow) => this.canUpdate && row.status === DISPOSAL_STATUS.REVIEW && !row.proposalId,
                    disabledReason: (row: ItemRow) => (row.reason === DISPOSAL_REASON.DUPLICATE ? 'Hồ sơ trùng lặp chỉ chờ đề nghị huỷ' : null),
                },
                {
                    type: ITEM_ACTIONS.RETAIN,
                    label: 'Giữ lại',
                    icon: 'pi pi-bookmark',
                    visible: (row: ItemRow) => this.canUpdate && row.status === DISPOSAL_STATUS.REVIEW && !row.proposalId,
                    disabledReason: (row: ItemRow) => (row.reason === DISPOSAL_REASON.DUPLICATE ? 'Hồ sơ trùng lặp chỉ chờ đề nghị huỷ' : null),
                },
                {
                    type: ITEM_ACTIONS.NOTE,
                    label: 'Sửa ghi chú',
                    icon: 'pi pi-pencil',
                    visible: (row: ItemRow) => this.canUpdate && row.status === DISPOSAL_STATUS.REVIEW,
                },
                { type: ITEM_ACTIONS.OPEN, label: 'Mở hồ sơ', icon: 'pi pi-external-link' },
            ],
        },
    ];

    year = new FormControl<number>(new Date().getFullYear(), { nonNullable: true });
    reason = new FormControl<number | null>(null);
    status = new FormControl<number | null>(null);
    keyword = new FormControl('', { nonNullable: true });

    years: { value: number; label: string }[] = [];
    rows: ItemRow[] = [];
    selection: ItemRow[] = [];
    lastScanText = '';
    scanning = false;
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = 20;
    override totalRecords = 0;

    readonly lockReason = (row: ItemRow): string | null => {
        if (row.status !== DISPOSAL_STATUS.REVIEW) return 'Chỉ chọn dòng Xem xét hủy';
        return row.proposalId ? `Đang ở đề nghị ${row.proposalCode}` : null;
    };

    override ngOnInit(): void {
        // Link thông báo quét mở đúng năm danh mục
        const year = Number(this._route.snapshot.queryParamMap.get('year'));
        if (year) this.year.setValue(year);
        this.keyword.valueChanges.pipe(debounceTime(400), distinctUntilChanged(), takeUntilDestroyed(this._destroyRef)).subscribe(() => this.search());
        this.loadYears();
        this.load();
    }

    loadYears() {
        this._disposalListService
            .findYears()
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res, false)) return;
                const years = res.data.includes(this.year.value) ? res.data : [this.year.value, ...res.data];
                this.years = years.map((year) => ({ value: year, label: `Danh mục năm ${year}` }));
            });
    }

    // Đổi bộ lọc thì bỏ chọn: một đề nghị chỉ gồm dòng cùng năm danh mục và người lập phải thấy dòng đang chọn
    search() {
        this.pageNumber = this.START_PAGE_NUMBER;
        this.selection = [];
        this.load();
    }

    load() {
        this.loading = true;
        this._disposalListService
            .findPaging({
                pageNumber: this.pageNumber,
                pageSize: this.pageSize,
                keyword: this.keyword.value.trim(),
                year: this.year.value,
                ...(this.reason.value ? { reason: this.reason.value } : {}),
                ...(this.status.value ? { status: this.status.value } : {}),
            })
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.rows = res.data.items.map((item) => ({
                    ...item,
                    levelName: item.level === DISPOSAL_LEVEL.DOCUMENT ? 'Tài liệu' : 'Hồ sơ',
                    maintenanceText: item.maintenanceName ?? item.maintenance ?? '',
                    sizeText:
                        item.level === DISPOSAL_LEVEL.DOCUMENT
                            ? item.numberOfPage != null ? `${item.numberOfPage} trang` : ''
                            : `${item.documentCount ?? 0} tài liệu · ${item.numberOfPage ?? 0} trang`,
                }));
                this.totalRecords = res.data.totalItems;
                // Dòng đã chọn nay bị khoá (vừa vào đề nghị của người khác) thì bỏ chọn, không thì ô khoá không bỏ tick được
                const lockedIds = new Set(this.rows.filter((row) => this.lockReason(row)).map((row) => row.id));
                this.selection = this.selection.filter((row) => !lockedIds.has(row.id));
                const lastScanDate = res.data.customData?.lastScanDate;
                this.lastScanText = lastScanDate ? Utils.formatDateView(lastScanDate, DATE_TIME_FORMAT) : '';
            });
    }

    onPageChange(event: PaginatorState) {
        this.pageNumber = (event.page ?? 0) + 1;
        this.pageSize = event.rows ?? this.pageSize;
        this.load();
    }

    onAction(event: ITableEvent<ItemRow>) {
        const item = event.row;
        if (!item) return;
        if (event.type === ITEM_ACTIONS.OPEN || event.field === 'code') {
            this._router.navigateByUrl(`${ARCHIVE_DOSSIER_URL}/${item.dossierId}`);
        } else if (event.type === ITEM_ACTIONS.EXTEND) {
            this._dialogService
                .open(DisposalExtendDialogComponent, { header: 'Gia hạn (đánh giá lại)', width: '40rem', modal: true, closable: true, data: { item } })
                ?.onClose.subscribe((changed) => changed && this.load());
        } else if (event.type === OPEN_PROPOSAL_ACTION) {
            this._router.navigateByUrl(disposalProposalUrl(item.proposalId!));
        } else if (event.type === ITEM_ACTIONS.RETAIN) {
            this._dialogService
                .open(DisposalRetainDialogComponent, { header: 'Giữ lại', width: '36rem', modal: true, closable: true, data: { item } })
                ?.onClose.subscribe((changed) => changed && this.load());
        } else if (event.type === ITEM_ACTIONS.NOTE) {
            this._dialogService
                .open(DisposalNoteDialogComponent, { header: 'Sửa ghi chú', width: '36rem', modal: true, closable: true, data: { item } })
                ?.onClose.subscribe((changed) => changed && this.load());
        }
    }

    scan() {
        this.scanning = true;
        this._disposalListService
            .scan()
            .pipe(
                finalize(() => (this.scanning = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res, false)) return;
                const result = res.data;
                const duplicate = result.duplicateDossierCount ? `, bù ${result.duplicateDossierCount} hồ sơ trùng lặp` : '';
                this.messageSuccess(
                    `Đã đưa ${result.expiredDossierCount} hồ sơ, ${result.expiredDocumentCount} tài liệu vào danh mục năm ${result.listYear}${duplicate}`,
                );
                this.year.setValue(result.listYear);
                this.loadYears();
                this.search();
            });
    }

    // Đóng hộp mà không lập được thì tải lại: dòng có thể vừa vào đề nghị của người khác
    openCreateProposal() {
        this._dialogService
            .open(ProposalCreateDialogComponent, {
                header: 'Lập đề nghị hủy',
                width: '44rem',
                modal: true,
                closable: true,
                data: { listYear: this.year.value, items: this.selection },
            })
            ?.onClose.subscribe((id?: number) => (id ? this._router.navigateByUrl(disposalProposalUrl(id)) : this.load()));
    }

    openExport() {
        this._dialogService.open(DisposalExportDialogComponent, {
            header: 'Kết xuất danh mục',
            width: '32rem',
            modal: true,
            closable: true,
            data: { year: this.year.value, years: this.years.map((option) => option.value) },
        });
    }
}
