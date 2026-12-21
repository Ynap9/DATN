import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { AppSelectComponent, BaseComponent, CellViewTypes, DataTable, IColumn, ITableEvent, PageHeader, SharedImports, TableEventTypes } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { PaginatorState } from 'primeng/paginator';
import { debounceTime, distinctUntilChanged, finalize, Subscription } from 'rxjs';
import { IFindPagingRegistration, IRegistrationAgencyOption, IViewRegistration } from '@/models/submission-registration.model';
import { SharedService } from '@/services/shared.service';
import { SubmissionRegistrationService } from '@/services/submission-registration.service';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import {
    REGISTRATION_NEW_PATH,
    REGISTRATION_PAGE_SIZE,
    REGISTRATION_STATUSES,
    REGISTRATION_URL,
    REGISTRATION_YEAR_FROM,
} from '@/shared/constants/submission.constants';
import { RegistrationDeadlineCellComponent } from './registration-deadline-cell.component';

const SEARCH_DEBOUNCE_MS = 400;
const RIGHT = 'text-align: right';
const NOWRAP = 'white-space: nowrap';

type RegistrationRow = IViewRegistration & { codeText: string; fondsText: string };

// Danh sách đăng ký nộp: cơ quan nộp thấy đăng ký của cơ quan mình, viên chức thấy mọi đăng ký trừ Nháp (BE lọc)
@Component({
    selector: 'app-registration-list',
    imports: [SharedImports, DataTable, PageHeader, AppSelectComponent],
    templateUrl: './registration-list.component.html',
})
export class RegistrationListComponent extends BaseComponent {
    private readonly _registrationService = inject(SubmissionRegistrationService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);
    private _loadSubscription?: Subscription;

    readonly isAgency = this._sharedService.isGranted(PermissionConstants.FUNCTION_REGISTRATION_SUBMIT);
    readonly breadcrumbs: MenuItem[] = [{ label: 'Thu nộp' }, { label: 'Đăng ký nộp' }];
    readonly statuses = REGISTRATION_STATUSES;
    readonly years = Array.from({ length: new Date().getFullYear() - REGISTRATION_YEAR_FROM + 1 }, (_, i) => new Date().getFullYear() - i).map((year) => ({
        value: year,
        label: `Năm ${year}`,
    }));

    keyword = new FormControl('', { nonNullable: true });
    status = new FormControl<number | null>(null);
    agencyId = new FormControl<number | null>(null);
    year = new FormControl<number | null>(new Date().getFullYear());
    agencies: IRegistrationAgencyOption[] = [];
    rows: RegistrationRow[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = REGISTRATION_PAGE_SIZE;
    override totalRecords = 0;

    readonly columns: IColumn<RegistrationRow>[] = [
        { header: 'Mã yêu cầu', field: 'codeText', clickable: true, cellStyle: 'font-weight: 600; ' + NOWRAP },
        ...(this.isAgency ? [] : [{ header: 'Cơ quan nộp', field: 'agencyName' }]),
        { header: 'Phông', field: 'fondsText' },
        { header: 'Loại mục lục', field: 'catalogTypeName', cellStyle: NOWRAP },
        { header: 'Số hồ sơ / tài liệu', field: 'catalogItemCount', headerContainerStyle: RIGHT, cellStyle: RIGHT },
        {
            header: 'Trạng thái',
            field: 'status',
            cellViewType: CellViewTypes.BADGE,
            badge: (row) => {
                const status = REGISTRATION_STATUSES.find((item) => item.value === row.status);
                return { label: status?.label ?? row.statusName, tone: status?.tone ?? 'gray' };
            },
        },
        {
            header: 'Hạn trả lời',
            field: 'responseDeadline',
            cellViewType: CellViewTypes.CUSTOM_COMP,
            customComponent: RegistrationDeadlineCellComponent,
            headerContainerStyle: 'width: 120px',
        },
        { header: 'Ngày gửi', field: 'firstSubmittedDate', cellViewType: CellViewTypes.DATE, dateFormat: 'dd/MM/yyyy', headerContainerStyle: 'width: 120px' },
    ];

    override ngOnInit(): void {
        // Trang chủ mở kèm ?status=: xem mọi năm để không sót đăng ký quá hạn của năm khác
        const status = Number(this._activatedRoute.snapshot.queryParamMap.get('status'));
        if (REGISTRATION_STATUSES.some((item) => item.value === status)) {
            this.status.setValue(status);
            this.year.setValue(null);
        }
        this.keyword.valueChanges
            .pipe(debounceTime(SEARCH_DEBOUNCE_MS), distinctUntilChanged(), takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.search());
        if (!this.isAgency) {
            this._registrationService
                .findAgencies()
                .pipe(takeUntilDestroyed(this._destroyRef))
                .subscribe((res) => {
                    if (this.isResponseSucceed(res, false)) this.agencies = res.data;
                });
        }
        this.load();
    }

    load() {
        const query: IFindPagingRegistration = { pageNumber: this.pageNumber, pageSize: this.pageSize };
        const keyword = this.keyword.value.trim();
        if (keyword) query.keyword = keyword;
        if (this.status.value) query.status = this.status.value;
        if (this.agencyId.value) query.agencyId = this.agencyId.value;
        if (this.year.value) query.year = this.year.value;

        // Huỷ lượt nạp đang chạy để kết quả cũ không đè bộ lọc mới
        this._loadSubscription?.unsubscribe();
        this.loading = true;
        this._loadSubscription = this._registrationService
            .findPaging(query)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) {
                    this.rows = res.data.items.map((item) => ({
                        ...item,
                        codeText: item.code ?? 'Chưa gửi',
                        fondsText: item.fondsName ?? (item.proposedFondsName ? `Đề nghị: ${item.proposedFondsName}` : '—'),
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

    onAction(event: ITableEvent<RegistrationRow>) {
        if (event.type === TableEventTypes.CELL_CLICK) {
            this.router.navigate([REGISTRATION_URL, event.row!.id]);
        }
    }

    create() {
        this.router.navigate([REGISTRATION_URL, REGISTRATION_NEW_PATH]);
    }
}
