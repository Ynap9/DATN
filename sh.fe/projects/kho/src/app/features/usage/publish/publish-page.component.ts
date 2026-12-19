import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { AppSelectComponent, BaseComponent, CellViewTypes, DataTable, IColumn, ITableEvent, PageHeader, SharedImports, TableEventTypes, Utils } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { PaginatorState } from 'primeng/paginator';
import { debounceTime, distinctUntilChanged, finalize } from 'rxjs';
import { IPublishRequest } from '@/models/publish-request.model';
import { PublishRequestService } from '@/services/publish-request.service';
import { SharedService } from '@/services/shared.service';
import { findBadge } from '@/shared/constants/archive.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { PUBLISH_REQUEST_STATUS, PUBLISH_REQUEST_STATUSES, USAGE_PUBLISH_URL } from '@/shared/constants/usage.constants';
import { IPublishRequestDialogData, PublishRequestDialogComponent } from './publish-request-dialog/publish-request-dialog.component';

type RequestRow = IPublishRequest & { dateText: string };

// Đề xuất công bố mới → cũ, lọc trạng thái (mặc định Chờ duyệt), tìm theo mã / người đề xuất; bấm mã mở đề xuất để xem và duyệt.
// Thông báo mở màn với ?id= thì mở luôn đề xuất đó
@Component({
    selector: 'app-publish-page',
    imports: [SharedImports, DataTable, PageHeader, AppSelectComponent],
    template: `
        <app-page-header title="Công bố" [breadcrumbs]="breadcrumbs" />
        <p class="mt-0 mb-4 text-sm text-muted-color">
            Viên chức lưu trữ đề xuất mức công bố từ màn Hồ sơ lưu trữ (chọn nhiều hồ sơ); Lãnh đạo lưu trữ duyệt. Trưng bày chuyên đề bật ở màn Chuyên đề.
        </p>
        <div class="mb-4 flex flex-wrap items-center gap-3">
            <input pInputText class="w-full sm:w-72" placeholder="Tìm theo mã đề xuất, người đề xuất" [formControl]="keyword" />
            <app-select class="w-full sm:w-44" placeholder="Mọi trạng thái" [formControl]="status" [options]="statuses" optionLabel="label" optionValue="value"
                [showClear]="true" (onChange)="search()" />
            <span class="text-sm text-muted-color">{{ totalRecords }} đề xuất</span>
        </div>
        <app-data-table [columns]="columns" [data]="rows" [loading]="loading" [pageNumber]="pageNumber" [pageSize]="pageSize" [total]="totalRecords"
            (pageChange)="onPageChange($event)" (action)="onAction($event)" />
    `,
})
export class PublishPageComponent extends BaseComponent {
    private readonly _publishRequestService = inject(PublishRequestService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly canApprove = this._sharedService.isGranted(PermissionConstants.FUNCTION_PUBLISH_APPROVE);
    readonly breadcrumbs: MenuItem[] = [{ label: 'Khai thác' }, { label: 'Công bố' }];
    readonly statuses = PUBLISH_REQUEST_STATUSES;
    readonly columns: IColumn<RequestRow>[] = [
        { header: 'Mã', field: 'code', clickable: true, cellStyle: 'font-weight: 600; white-space: nowrap' },
        { header: 'Người đề xuất', field: 'proposedByName', cellStyle: 'white-space: nowrap' },
        { header: 'Ngày', field: 'dateText', cellStyle: 'white-space: nowrap' },
        { header: 'Hồ sơ', field: 'dossierCount', headerContainerStyle: 'text-align: right', cellStyle: 'text-align: right' },
        { header: 'Lý do', field: 'reason', cellStyle: 'min-width: 240px' },
        { header: 'Trạng thái', field: 'status', cellViewType: CellViewTypes.BADGE, badge: (row) => findBadge(PUBLISH_REQUEST_STATUSES, row.status) },
    ];

    keyword = new FormControl('', { nonNullable: true });
    status = new FormControl<number | null>(PUBLISH_REQUEST_STATUS.PENDING);
    rows: RequestRow[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = 25;
    override totalRecords = 0;

    override ngOnInit(): void {
        this.keyword.valueChanges
            .pipe(debounceTime(400), distinctUntilChanged(), takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.search());
        this._activatedRoute.queryParamMap.pipe(takeUntilDestroyed(this._destroyRef)).subscribe((params) => {
            const id = Number(params.get('id'));
            if (!id) return;
            this.router.navigate([USAGE_PUBLISH_URL], { replaceUrl: true });
            this.openRequest(id);
        });
        this.load();
    }

    load() {
        this.loading = true;
        this._publishRequestService
            .findPaging({
                pageNumber: this.pageNumber,
                pageSize: this.pageSize,
                keyword: this.keyword.value,
                ...(this.status.value ? { status: this.status.value } : {}),
            })
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.rows = res.data.items.map((request) => ({ ...request, dateText: Utils.formatDateView(request.proposedDate, 'DD/MM/YYYY') }));
                this.totalRecords = res.data.totalItems;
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

    onAction(event: ITableEvent<RequestRow>) {
        if (event.type === TableEventTypes.CELL_CLICK && event.row) this.openRequest(event.row.id);
    }

    openRequest(requestId: number) {
        const data: IPublishRequestDialogData = { requestId, canApprove: this.canApprove };
        this._dialogService
            .open(PublishRequestDialogComponent, { header: 'Đề xuất công bố', width: '60rem', modal: true, closable: true, data })
            ?.onClose.subscribe((decided) => decided && this.load());
    }
}
