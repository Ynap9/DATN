import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { AppSelectComponent, BaseComponent, CellViewTypes, DataTable, IColumn, ITableEvent, PageHeader, SharedImports, Utils } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { PaginatorState } from 'primeng/paginator';
import { debounceTime, distinctUntilChanged, finalize } from 'rxjs';
import { IStorageMedium } from '@/models/storage-medium.model';
import { SharedService } from '@/services/shared.service';
import { StorageMediumService } from '@/services/storage-medium.service';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import {
    formatCapacity,
    STORAGE_MEDIUM_DEADLINES,
    STORAGE_MEDIUM_STATUS,
    STORAGE_MEDIUM_STATUSES,
    STORAGE_MEDIUM_TYPES,
    storageMediumBadge,
} from '@/shared/constants/storage-medium.constants';
import { StorageMediumFormComponent } from './storage-medium-form/storage-medium-form.component';
import { StorageMediumStatusDialogComponent } from './storage-medium-status-dialog/storage-medium-status-dialog.component';

const MEDIUM_ACTIONS = {
    EDIT: 'edit',
    STATUS: 'status',
    DELETE: 'delete',
} as const;

const DATE_FORMAT = 'DD/MM/YYYY';
const RIGHT = 'text-align: right';
const NOWRAP = 'white-space: nowrap';

type MediumRow = IStorageMedium & { capacityText: string; inUseText: string; durabilityText: string; deadlineText: string };

// Sổ phương tiện lưu trữ (TT05 Đ30.4): hạn chuyển đổi trước ngày hết độ bền 1 năm, cờ vàng / đỏ chỉ để nhìn, không nhắc
@Component({
    selector: 'app-storage-medium-page',
    imports: [SharedImports, DataTable, PageHeader, AppSelectComponent],
    template: `
        <app-page-header title="Sổ phương tiện lưu trữ" [breadcrumbs]="breadcrumbs" />

        <div class="mb-4 flex flex-wrap items-center gap-3">
            <input pInputText class="w-full sm:w-72" placeholder="Tìm theo mã, tên" [formControl]="keyword" />
            <app-select class="w-full sm:w-44" placeholder="Mọi loại" [formControl]="type" [options]="types" optionLabel="label" optionValue="value"
                [showClear]="true" (onChange)="search()" />
            <app-select class="w-full sm:w-44" placeholder="Mọi trạng thái" [formControl]="status" [options]="statuses" optionLabel="label" optionValue="value"
                [showClear]="true" (onChange)="search()" />
            <app-select class="w-full sm:w-56" placeholder="Mọi hạn chuyển đổi" [formControl]="deadline" [options]="deadlines" optionLabel="label"
                optionValue="value" [showClear]="true" (onChange)="search()" />
            @if (canUpdate) {
                <p-button class="ml-auto" icon="pi pi-plus" label="Thêm phương tiện" (onClick)="openForm()" />
            }
        </div>

        <app-data-table [columns]="columns" [data]="rows" [loading]="loading" [pageNumber]="pageNumber" [pageSize]="pageSize" [total]="totalRecords"
            (pageChange)="onPageChange($event)" (action)="onAction($event)" />
    `,
})
export class StorageMediumPageComponent extends BaseComponent {
    private readonly _storageMediumService = inject(StorageMediumService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly canUpdate = this._sharedService.isGranted(PermissionConstants.FUNCTION_STORAGE_MEDIUM_UPDATE);
    readonly breadcrumbs: MenuItem[] = [{ label: 'Tài liệu lưu trữ' }, { label: 'Sổ phương tiện' }];
    readonly types = STORAGE_MEDIUM_TYPES;
    readonly statuses = STORAGE_MEDIUM_STATUSES;
    readonly deadlines = STORAGE_MEDIUM_DEADLINES;
    readonly columns: IColumn<MediumRow>[] = [
        { header: 'Mã', field: 'code', clickable: this.canUpdate, cellStyle: `font-weight: 600; ${NOWRAP}` },
        { header: 'Tên', field: 'name', cellStyle: 'min-width: 220px' },
        { header: 'Loại', field: 'typeName', cellStyle: NOWRAP },
        { header: 'Mục đích', field: 'purposeName', cellStyle: NOWRAP },
        { header: 'Dung lượng', field: 'capacityText', headerContainerStyle: RIGHT, cellStyle: `${RIGHT}; ${NOWRAP}` },
        { header: 'Đưa vào dùng', field: 'inUseText', cellStyle: NOWRAP },
        { header: 'Độ bền', field: 'durabilityText', cellStyle: NOWRAP },
        { header: 'Hạn chuyển đổi', field: 'deadlineText', cellStyle: NOWRAP },
        { header: 'Trạng thái', field: 'status', cellViewType: CellViewTypes.BADGE, badge: (row) => storageMediumBadge(row) },
        ...(this.canUpdate
            ? [
                  {
                      header: 'Thao tác',
                      cellViewType: CellViewTypes.ACTIONS,
                      headerContainerStyle: 'width: 90px; text-align: center',
                      actions: [
                          { type: MEDIUM_ACTIONS.EDIT, label: 'Sửa', icon: 'pi pi-pencil' },
                          {
                              type: MEDIUM_ACTIONS.STATUS,
                              label: 'Đổi trạng thái',
                              icon: 'pi pi-sync',
                              visible: (row: MediumRow) => row.status === STORAGE_MEDIUM_STATUS.IN_USE,
                          },
                          {
                              type: MEDIUM_ACTIONS.DELETE,
                              label: 'Xoá',
                              icon: 'pi pi-trash',
                              severity: 'danger' as const,
                              disabledReason: (row: MediumRow) =>
                                  row.status === STORAGE_MEDIUM_STATUS.CONVERTED ? 'Đã chuyển đổi, giữ làm lịch sử' : null,
                          },
                      ],
                  },
              ]
            : []),
    ];

    keyword = new FormControl('', { nonNullable: true });
    type = new FormControl<number | null>(null);
    status = new FormControl<number | null>(null);
    deadline = new FormControl<number | null>(null);

    rows: MediumRow[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = 25;
    override totalRecords = 0;

    override ngOnInit(): void {
        this.keyword.valueChanges.pipe(debounceTime(400), distinctUntilChanged(), takeUntilDestroyed(this._destroyRef)).subscribe(() => this.search());
        this.load();
    }

    search() {
        this.pageNumber = this.START_PAGE_NUMBER;
        this.load();
    }

    load() {
        this.loading = true;
        this._storageMediumService
            .findPaging({
                pageNumber: this.pageNumber,
                pageSize: this.pageSize,
                keyword: this.keyword.value.trim(),
                ...(this.type.value ? { type: this.type.value } : {}),
                ...(this.status.value ? { status: this.status.value } : {}),
                ...(this.deadline.value ? { deadline: this.deadline.value } : {}),
            })
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.rows = res.data.items.map((medium) => ({
                    ...medium,
                    capacityText: formatCapacity(medium.capacityGb),
                    inUseText: Utils.formatDateView(medium.inUseDate, DATE_FORMAT),
                    durabilityText: medium.durabilityEndDate
                        ? `đến ${Utils.formatDateView(medium.durabilityEndDate, DATE_FORMAT)}`
                        : `${medium.durabilityYears} năm`,
                    deadlineText: Utils.formatDateView(medium.convertDeadline, DATE_FORMAT),
                }));
                this.totalRecords = res.data.totalItems;
            });
    }

    onPageChange(event: PaginatorState) {
        this.pageNumber = (event.page ?? 0) + 1;
        this.pageSize = event.rows ?? this.pageSize;
        this.load();
    }

    onAction(event: ITableEvent<MediumRow>) {
        const medium = event.row;
        if (!medium) return;
        if (event.type === MEDIUM_ACTIONS.EDIT || event.field === 'code') {
            this.openForm(medium.id);
        } else if (event.type === MEDIUM_ACTIONS.STATUS) {
            this._dialogService
                .open(StorageMediumStatusDialogComponent, { header: `Đổi trạng thái ${medium.code}`, width: '36rem', modal: true, closable: true, data: { medium } })
                ?.onClose.subscribe((changed) => changed && this.load());
        } else if (event.type === MEDIUM_ACTIONS.DELETE) {
            this.confirmDelete({ header: 'Xoá phương tiện', message: `Xoá phương tiện ${medium.code}?`, acceptLabel: 'Xoá' }, () =>
                this._storageMediumService
                    .delete(medium.id)
                    .pipe(takeUntilDestroyed(this._destroyRef))
                    .subscribe((res) => this.isResponseSucceed(res, true, 'Đã xoá phương tiện') && this.load()),
            );
        }
    }

    openForm(id?: number) {
        this._dialogService
            .open(StorageMediumFormComponent, { header: id ? 'Sửa phương tiện' : 'Thêm phương tiện', width: '48rem', modal: true, closable: true, data: { id } })
            ?.onClose.subscribe((savedId?: number) => savedId && this.load());
    }
}
