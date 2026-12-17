import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { AppSelectComponent, BaseComponent, CellViewTypes, DataTable, IColumn, ITableEvent, PageHeader, SharedImports, TableEventTypes } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { PaginatorState } from 'primeng/paginator';
import { debounceTime, distinctUntilChanged, finalize } from 'rxjs';
import { IViewAgency } from '@/models/agency.model';
import { AgencyService } from '@/services/agency.service';
import { SharedService } from '@/services/shared.service';
import { AGENCY_STATUS, AGENCY_STATUSES, AGENCY_URL } from '@/shared/constants/category.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { AgencyFormComponent } from './agency-form/agency-form.component';

const CENTER = 'text-align: center';
const RIGHT = 'text-align: right';

const AGENCY_ACTIONS = {
    VIEW: 'view',
    EDIT: 'edit',
    DEACTIVATE: 'deactivate',
    ACTIVATE: 'activate',
} as const;

type AgencyRow = IViewAgency & { fondsText: string };

@Component({
    selector: 'app-agency-list',
    imports: [SharedImports, DataTable, PageHeader, AppSelectComponent],
    templateUrl: './agency-list.component.html',
})
export class AgencyListComponent extends BaseComponent {
    private readonly _agencyService = inject(AgencyService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly canUpdate = this._sharedService.isGranted(PermissionConstants.FUNCTION_AGENCY_UPDATE);
    readonly breadcrumbs: MenuItem[] = [{ label: 'Danh mục' }, { label: 'Cơ quan nộp' }];
    readonly statuses = AGENCY_STATUSES;

    keyword = new FormControl('', { nonNullable: true });
    status = new FormControl<number | null>(null);
    agencies: AgencyRow[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = 10;
    override totalRecords = 0;

    readonly columns: IColumn<AgencyRow>[] = [
        { header: 'Mã cơ quan', field: 'code', clickable: true, cellStyle: 'font-weight: 600; white-space: nowrap' },
        { header: 'Tên cơ quan', field: 'name' },
        { header: 'Cấp trên', field: 'parentName' },
        { header: 'Phông', field: 'fondsText', cellClass: 'text-muted-color' },
        { header: 'Tài khoản', field: 'accountCount', headerContainerStyle: RIGHT, cellStyle: RIGHT },
        {
            header: 'Trạng thái',
            field: 'status',
            cellViewType: CellViewTypes.BADGE,
            badge: (row) => {
                const status = AGENCY_STATUSES.find((item) => item.value === row.status);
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
                { type: AGENCY_ACTIONS.VIEW, label: 'Xem', icon: 'pi pi-eye' },
                ...(this.canUpdate
                    ? [
                          { type: AGENCY_ACTIONS.EDIT, label: 'Sửa', icon: 'pi pi-pencil' },
                          { type: AGENCY_ACTIONS.DEACTIVATE, label: 'Ngừng nộp', icon: 'pi pi-ban', visible: (row: AgencyRow) => row.status === AGENCY_STATUS.ACTIVE },
                          { type: AGENCY_ACTIONS.ACTIVATE, label: 'Hoạt động lại', icon: 'pi pi-replay', visible: (row: AgencyRow) => row.status === AGENCY_STATUS.INACTIVE },
                      ]
                    : []),
            ],
        },
    ];

    override ngOnInit(): void {
        this.keyword.valueChanges
            .pipe(debounceTime(400), distinctUntilChanged(), takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.search());
        this.load();
    }

    load() {
        const status = this.status.value;

        this.loading = true;
        this._agencyService
            .findPaging({ pageNumber: this.pageNumber, pageSize: this.pageSize, keyword: this.keyword.value, ...(status ? { status } : {}) })
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) {
                    this.agencies = res.data.items.map((agency) => ({
                        ...agency,
                        fondsText: agency.fondsCodes?.length ? agency.fondsCodes.join(', ') : 'Chưa có',
                    }));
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

    onAction(event: ITableEvent<AgencyRow>) {
        const agency = event.row!;
        if (event.type === AGENCY_ACTIONS.VIEW || event.type === TableEventTypes.CELL_CLICK) {
            this.router.navigate([AGENCY_URL, agency.id]);
        } else if (event.type === AGENCY_ACTIONS.EDIT) {
            this.openForm(agency.id);
        } else if (event.type === AGENCY_ACTIONS.DEACTIVATE) {
            this.confirmChangeStatus(agency, AGENCY_STATUS.INACTIVE);
        } else if (event.type === AGENCY_ACTIONS.ACTIVATE) {
            this.confirmChangeStatus(agency, AGENCY_STATUS.ACTIVE);
        }
    }

    // Sửa thì form tự tải chi tiết theo id để có đủ trường
    openForm(agencyId?: number) {
        this._dialogService
            .open(AgencyFormComponent, { header: agencyId ? 'Sửa cơ quan nộp' : 'Thêm cơ quan nộp', width: '44rem', modal: true, closable: true, data: { agencyId } })
            ?.onClose.subscribe((changed) => changed && this.load());
    }

    private confirmChangeStatus(agency: AgencyRow, status: number) {
        const deactivate = status === AGENCY_STATUS.INACTIVE;
        const header = deactivate ? 'Ngừng nộp' : 'Hoạt động lại';
        const message = deactivate
            ? `Chuyển ${agency.name} sang Ngừng nộp? Cơ quan sẽ không được cấp thêm tài khoản.`
            : `Cho ${agency.name} hoạt động lại?`;
        const call = () =>
            this._agencyService
                .changeStatus(agency.id, status)
                .pipe(takeUntilDestroyed(this._destroyRef))
                .subscribe((res) => {
                    if (this.isResponseSucceed(res, true, 'Đã đổi trạng thái cơ quan')) {
                        this.load();
                    }
                });
        if (deactivate) {
            this.confirmDelete({ header, message, acceptLabel: 'Ngừng nộp' }, call);
        } else {
            this.confirmAction({ header, message }, call);
        }
    }
}
