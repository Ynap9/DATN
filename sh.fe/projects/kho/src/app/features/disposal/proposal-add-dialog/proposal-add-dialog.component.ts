import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { BaseComponent, CellViewTypes, DataTable, IColumn, SharedImports } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { PaginatorState } from 'primeng/paginator';
import { debounceTime, distinctUntilChanged, finalize } from 'rxjs';
import { IDisposalListItem } from '@/models/disposal-list.model';
import { DisposalListService } from '@/services/disposal-list.service';
import { DISPOSAL_STATUS } from '@/shared/constants/disposal.constants';
import { DisposalWarningCellComponent } from '../disposal-list/disposal-warning-cell.component';

const PAGE_SIZE = 10;

// Chọn thêm dòng Xem xét hủy cùng năm danh mục vào đề nghị đang sửa; đóng trả các dòng đã chọn, màn chi tiết lưu sau
@Component({
    selector: 'app-proposal-add-dialog',
    imports: [SharedImports, DataTable],
    template: `
        <input pInputText class="mb-3 w-full sm:w-80" placeholder="Tìm theo mã, tiêu đề" [formControl]="keyword" />
        <app-data-table
            [columns]="columns"
            [data]="rows"
            [loading]="loading"
            [pageNumber]="pageNumber"
            [pageSize]="pageSize"
            [total]="totalRecords"
            [selectable]="true"
            [(selection)]="selection"
            [selectionPageOnly]="true"
            [rowDisabledReason]="lockReason"
            (pageChange)="onPageChange($event)"
        />
        <div class="mt-4 flex justify-end gap-2">
            <p-button label="Hủy" severity="secondary" [outlined]="true" (onClick)="close()" />
            <p-button
                [label]="selection.length ? 'Thêm ' + selection.length + ' dòng' : 'Thêm dòng'"
                [disabled]="!selection.length"
                (onClick)="submit()"
            />
        </div>
    `,
})
export class ProposalAddDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _disposalListService = inject(DisposalListService);
    private readonly _destroyRef = inject(DestroyRef);
    private readonly _listYear: number = this._config.data.listYear;
    private readonly _proposalId: number = this._config.data.proposalId;
    private readonly _currentIds: ReadonlySet<number> = this._config.data.currentIds;

    readonly columns: IColumn<IDisposalListItem>[] = [
        { header: 'Mã lưu trữ', field: 'code', cellStyle: 'font-weight: 600; white-space: nowrap' },
        { header: 'Tiêu đề / trích yếu', field: 'title' },
        { header: 'Lý do hủy', field: 'reasonText' },
        { header: '', key: 'warnings', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: DisposalWarningCellComponent },
    ];
    keyword = new FormControl('', { nonNullable: true });
    rows: IDisposalListItem[] = [];
    selection: IDisposalListItem[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = PAGE_SIZE;
    override totalRecords = 0;

    // Dòng vừa gỡ mà chưa lưu vẫn thuộc đề nghị này ở máy chủ nên được chọn lại
    readonly lockReason = (row: IDisposalListItem): string | null => {
        if (this._currentIds.has(row.id)) return 'Đã có trong đề nghị';
        return row.proposalId && row.proposalId !== this._proposalId ? `Đang ở đề nghị ${row.proposalCode}` : null;
    };

    override ngOnInit(): void {
        this.keyword.valueChanges.pipe(debounceTime(400), distinctUntilChanged(), takeUntilDestroyed(this._destroyRef)).subscribe(() => {
            this.pageNumber = this.START_PAGE_NUMBER;
            this.load();
        });
        this.load();
    }

    load() {
        this.loading = true;
        this._disposalListService
            .findPaging({
                pageNumber: this.pageNumber,
                pageSize: this.pageSize,
                keyword: this.keyword.value.trim(),
                year: this._listYear,
                status: DISPOSAL_STATUS.REVIEW,
            })
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.rows = res.data.items;
                this.totalRecords = res.data.totalItems;
            });
    }

    onPageChange(event: PaginatorState) {
        this.pageNumber = (event.page ?? 0) + 1;
        this.pageSize = event.rows ?? this.pageSize;
        this.load();
    }

    close() {
        this._ref.close();
    }

    submit() {
        this._ref.close(this.selection);
    }
}
