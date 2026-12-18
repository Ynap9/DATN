import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { AppSelectComponent, BaseComponent, CellViewTypes, DataTable, IColumn, ITableEvent, PageHeader, SharedImports, TableEventTypes } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { PaginatorState } from 'primeng/paginator';
import { debounceTime, distinctUntilChanged, finalize } from 'rxjs';
import { IAgencySelect } from '@/models/agency.model';
import { IFindPagingFonds, IViewFondsListItem } from '@/models/fonds.model';
import { AgencyService } from '@/services/agency.service';
import { FondsService } from '@/services/fonds.service';
import { SharedService } from '@/services/shared.service';
import { FONDS_STATUSES, FONDS_TYPES, FONDS_URL } from '@/shared/constants/archive.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { FondsFormDialogComponent } from './fonds-form-dialog/fonds-form-dialog.component';
import { FondsYearCellComponent } from './fonds-year-cell.component';

const CENTER = 'text-align: center';
const RIGHT = 'text-align: right';
const SEARCH_DEBOUNCE_MS = 400;

const FONDS_ACTIONS = {
    VIEW: 'view',
    EDIT: 'edit',
} as const;

type FondsRow = IViewFondsListItem & { typeText: string };

// Danh sách phông / công trình / sưu tập (TT05 Đ4.1a); thời gian tài liệu và số hồ sơ BE tự tính từ hồ sơ
@Component({
    selector: 'app-fonds-list',
    imports: [SharedImports, DataTable, PageHeader, AppSelectComponent],
    templateUrl: './fonds-list.component.html',
})
export class FondsListComponent extends BaseComponent {
    private readonly _fondsService = inject(FondsService);
    private readonly _agencyService = inject(AgencyService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly canUpdate = this._sharedService.isGranted(PermissionConstants.FUNCTION_FONDS_UPDATE);
    readonly breadcrumbs: MenuItem[] = [{ label: 'Tài liệu lưu trữ' }, { label: 'Phông lưu trữ' }];
    readonly types = FONDS_TYPES;
    readonly statuses = FONDS_STATUSES;

    keyword = new FormControl('', { nonNullable: true });
    type = new FormControl<number | null>(null);
    agencyId = new FormControl<number | null>(null);
    status = new FormControl<number | null>(null);
    agencies: IAgencySelect[] = [];
    rows: FondsRow[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = 10;
    override totalRecords = 0;

    readonly columns: IColumn<FondsRow>[] = [
        { header: 'Mã', field: 'code', clickable: true, cellStyle: 'font-weight: 600; white-space: nowrap' },
        { header: 'Tên', field: 'name' },
        { header: 'Loại', field: 'typeText', cellStyle: 'white-space: nowrap' },
        { header: 'Cơ quan hình thành', field: 'agencyName' },
        { header: 'Thời gian tài liệu', field: 'fromYear', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: FondsYearCellComponent },
        { header: 'Hồ sơ', field: 'dossierCount', headerContainerStyle: RIGHT, cellStyle: RIGHT },
        {
            header: 'Trạng thái',
            field: 'status',
            cellViewType: CellViewTypes.BADGE,
            badge: (row) => {
                const status = FONDS_STATUSES.find((item) => item.value === row.status);
                return { label: status?.label ?? String(row.status), tone: status?.tone ?? 'gray' };
            },
            headerContainerStyle: CENTER,
            cellStyle: CENTER,
        },
        {
            header: 'Thao tác',
            cellViewType: CellViewTypes.ACTIONS,
            headerContainerStyle: 'width: 100px; text-align: center',
            actions: [
                { type: FONDS_ACTIONS.VIEW, label: 'Xem', icon: 'pi pi-eye' },
                ...(this.canUpdate ? [{ type: FONDS_ACTIONS.EDIT, label: 'Sửa', icon: 'pi pi-pencil' }] : []),
            ],
        },
    ];

    override ngOnInit(): void {
        this.keyword.valueChanges
            .pipe(debounceTime(SEARCH_DEBOUNCE_MS), distinctUntilChanged(), takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.search());
        // Lọc theo cơ quan cần cả cơ quan Ngừng nộp vì phông cũ vẫn trỏ tới
        this._agencyService
            .findForSelect(true)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res, false)) this.agencies = res.data;
            });
        this.load();
    }

    load() {
        const query: IFindPagingFonds = { pageNumber: this.pageNumber, pageSize: this.pageSize };
        const keyword = this.keyword.value.trim();
        if (keyword) query.keyword = keyword;
        if (this.type.value) query.type = this.type.value;
        if (this.agencyId.value) query.agencyId = this.agencyId.value;
        if (this.status.value) query.status = this.status.value;

        this.loading = true;
        this._fondsService
            .findPaging(query)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) {
                    this.rows = res.data.items.map((fonds) => ({ ...fonds, typeText: FONDS_TYPES.find((type) => type.value === fonds.type)?.label ?? '' }));
                    this.totalRecords = res.data.totalItems;
                }
            });
    }

    search() {
        this.pageNumber = this.START_PAGE_NUMBER;
        this.load();
    }

    onPageChange(event: PaginatorState) {
        this.pageNumber = (event.page ?? 0) + 1;
        this.pageSize = event.rows ?? this.pageSize;
        this.load();
    }

    onAction(event: ITableEvent<FondsRow>) {
        const fonds = event.row!;
        if (event.type === FONDS_ACTIONS.VIEW || event.type === TableEventTypes.CELL_CLICK) {
            this.router.navigate([FONDS_URL, fonds.id]);
        } else if (event.type === FONDS_ACTIONS.EDIT) {
            this.openForm(fonds.id);
        }
    }

    // Thêm xong thì mở luôn chi tiết phông mới để dựng phương án phân loại
    openForm(fondsId?: number) {
        this._dialogService
            .open(FondsFormDialogComponent, { header: fondsId ? 'Sửa phông' : 'Thêm phông', width: '44rem', modal: true, closable: true, data: { fondsId } })
            ?.onClose.subscribe((result: number | boolean | undefined) => {
                if (!result) return;
                if (!fondsId && typeof result === 'number') {
                    this.router.navigate([FONDS_URL, result]);
                } else {
                    this.load();
                }
            });
    }
}
