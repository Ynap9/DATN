import { formatDate } from '@angular/common';
import { Component, DestroyRef, inject, LOCALE_ID } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { AppCalendarComponent, AppInputTextComponent, BaseComponent, CellViewTypes, DataTable, IColumn, PageHeader, SharedImports, Utils } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { DialogModule } from 'primeng/dialog';
import { PaginatorState } from 'primeng/paginator';
import { TabsModule } from 'primeng/tabs';
import { distinctUntilChanged, finalize, merge, skip, startWith, Subscription } from 'rxjs';
import { IFindPagingLedger, ILedgerRow, IReaderLedger } from '@/models/ledger.model';
import { LedgerService } from '@/services/ledger.service';
import { LEDGER_KIND, LEDGER_KINDS, LEDGER_PLACE_NAME_MAX_LENGTH, USAGE_PAGE_SIZE } from '@/shared/constants/usage.constants';
import { readErrorResponse } from '@/shared/utils/file-response';

const DATE_VALUE_FORMAT = 'yyyy-MM-dd';
const NOWRAP = 'white-space: nowrap';
const DATE_COLUMN = { cellViewType: CellViewTypes.DATE, dateFormat: 'dd/MM/yyyy', headerContainerStyle: 'width: 120px' } as const;

function onRealChange<T>(control: FormControl<T>) {
    return control.valueChanges.pipe(startWith(control.value), distinctUntilChanged(), skip(1));
}

// Cột đúng thứ tự mẫu TT06 (PL VI, VIII) của từng sổ
const LEDGER_COLUMNS: Record<number, IColumn<ILedgerRow>[]> = {
    [LEDGER_KIND.READER]: [
        { header: 'Ngày/tháng/năm', field: 'reviewedDate', ...DATE_COLUMN },
        { header: 'Họ và tên độc giả', field: 'fullName', cellStyle: 'font-weight: 600' },
        { header: 'Quốc tịch', field: 'nationalityName', cellStyle: NOWRAP },
        { header: 'Số định danh / CCCD / hộ chiếu', field: 'identityNo', cellStyle: NOWRAP },
        { header: 'Cơ quan công tác', field: 'organization' },
        { header: 'Chủ đề nghiên cứu', field: 'researchTopic' },
        { header: 'Địa chỉ, điện thoại', field: 'addressPhone' },
        { header: 'Ghi chú', field: 'note' },
    ],
    [LEDGER_KIND.READ_REQUEST]: [
        { header: 'Số phiếu yêu cầu', field: 'code', cellStyle: 'white-space: nowrap; font-weight: 600' },
        { header: 'Ngày/tháng/năm', field: 'receivedDate', ...DATE_COLUMN },
        { header: 'Họ tên độc giả', field: 'readerName' },
        { header: 'Tên phông hoặc khối tài liệu, mục lục số', field: 'fondsText' },
        { header: 'Ký hiệu hồ sơ, tài liệu', field: 'fileCodes' },
        { header: 'Tổng số hồ sơ', field: 'dossierCount', headerContainerStyle: 'width: 110px' },
    ],
    [LEDGER_KIND.COPY_REQUEST]: [
        { header: 'Số phiếu yêu cầu', field: 'code', cellStyle: 'white-space: nowrap; font-weight: 600' },
        { header: 'Ngày/tháng/năm', field: 'receivedDate', ...DATE_COLUMN },
        { header: 'Họ và tên độc giả', field: 'readerName' },
        { header: 'Tên phông hoặc khối tài liệu, mục lục số', field: 'fondsText' },
        { header: 'Tổng số trang', field: 'totalPages', headerContainerStyle: 'width: 110px' },
        { header: 'Hình thức xác thực', field: 'authTypeText' },
        { header: 'Định dạng bản sao', field: 'copyFormatText' },
        { header: 'Ghi chú', field: 'note' },
    ],
    [LEDGER_KIND.AUTH]: [
        { header: 'Số xác thực', field: 'authNo', cellStyle: 'white-space: nowrap; font-weight: 600' },
        { header: 'Ngày/tháng/năm xác thực', field: 'signedDate', ...DATE_COLUMN },
        { header: 'Tên văn bản/tài liệu', field: 'documentName' },
        { header: 'Số phiếu yêu cầu', field: 'requestCode', cellStyle: NOWRAP },
        { header: 'Người ký xác thực', field: 'signerName' },
        { header: 'Ghi chú', field: 'note' },
    ],
};

// Bốn sổ phục vụ độc giả: xem theo khoảng ngày (mặc định năm hiện tại), xuất Excel có tờ bìa cần địa danh
@Component({
    selector: 'app-ledger-page',
    imports: [SharedImports, DataTable, PageHeader, AppCalendarComponent, AppInputTextComponent, TabsModule, DialogModule],
    templateUrl: './ledger-page.component.html',
})
export class LedgerPageComponent extends BaseComponent {
    private readonly _ledgerService = inject(LedgerService);
    private readonly _destroyRef = inject(DestroyRef);
    private readonly _locale = inject(LOCALE_ID);
    private _loadSubscription?: Subscription;

    readonly breadcrumbs: MenuItem[] = [{ label: 'Khai thác' }, { label: 'Sổ và nhật ký' }];
    readonly kinds = LEDGER_KINDS;
    readonly placeNameMaxLength = String(LEDGER_PLACE_NAME_MAX_LENGTH);

    activeKind: number = LEDGER_KIND.READER;
    fromDate = new FormControl<string | null>(formatDate(new Date(new Date().getFullYear(), 0, 1), DATE_VALUE_FORMAT, this._locale));
    toDate = new FormControl<string | null>(formatDate(new Date(new Date().getFullYear(), 11, 31), DATE_VALUE_FORMAT, this._locale));
    placeName = new FormControl('', { nonNullable: true });
    rows: ILedgerRow[] = [];
    columns: IColumn<ILedgerRow>[] = LEDGER_COLUMNS[LEDGER_KIND.READER];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = USAGE_PAGE_SIZE;
    override totalRecords = 0;
    exportVisible = false;
    exporting = false;

    override ngOnInit(): void {
        merge(onRealChange(this.fromDate), onRealChange(this.toDate))
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.search());
        this.load();
    }

    onTabChange(kind: string | number | undefined) {
        this.activeKind = Number(kind);
        this.columns = LEDGER_COLUMNS[this.activeKind];
        this.rows = [];
        this.search();
    }

    load() {
        const query: IFindPagingLedger = { pageNumber: this.pageNumber, pageSize: this.pageSize };
        if (this.fromDate.value) query.fromDate = this.fromDate.value;
        if (this.toDate.value) query.toDate = this.toDate.value;
        const path = LEDGER_KINDS.find((k) => k.value === this.activeKind)!.path;

        // Huỷ lượt nạp đang chạy: lượt cũ (tab / khoảng ngày trước) trả về sau không được đè kết quả mới
        this._loadSubscription?.unsubscribe();
        this.loading = true;
        this._loadSubscription = this._ledgerService
            .findPaging(path, query)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.rows =
                    this.activeKind === LEDGER_KIND.READER
                        ? res.data.items.map((row) => {
                              const reader = row as IReaderLedger;
                              return { ...row, addressPhone: [reader.address, reader.phoneNumber].filter((v) => !!v).join(', ') };
                          })
                        : res.data.items;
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

    export() {
        const placeName = this.placeName.value.trim();
        if (!placeName) {
            this.messageWarning('Nhập địa danh in ở tờ bìa');
            return;
        }
        this.exporting = true;
        this._ledgerService
            .export({
                kind: this.activeKind,
                placeName,
                ...(this.fromDate.value ? { fromDate: this.fromDate.value } : {}),
                ...(this.toDate.value ? { toDate: this.toDate.value } : {}),
            })
            .pipe(
                finalize(() => (this.exporting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe(async (response) => {
                const error = await readErrorResponse(response);
                if (error) {
                    this.isResponseSucceed(error);
                    return;
                }
                this.exportVisible = false;
                Utils.makeDownload(response, this._ledgerService.api);
            });
    }
}
