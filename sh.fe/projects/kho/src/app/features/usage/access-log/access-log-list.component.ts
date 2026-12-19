import { formatDate } from '@angular/common';
import { Component, DestroyRef, inject, LOCALE_ID } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { AppCalendarComponent, AppSelectComponent, BaseComponent, CellViewTypes, DataTable, IColumn, PageHeader, SharedImports, Utils } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { PaginatorState } from 'primeng/paginator';
import { debounceTime, distinctUntilChanged, finalize, merge, skip, startWith, Subscription } from 'rxjs';
import { IAccessLogUser, IFindPagingAccessLog, IViewAccessLog } from '@/models/access-log.model';
import { AccessLogService } from '@/services/access-log.service';
import { ACCESS_LOG_ACTIONS, ACCESS_LOG_DEFAULT_RANGE_DAYS, ACCESS_LOG_PAGE_SIZE } from '@/shared/constants/access-log.constants';
import { readErrorResponse } from '@/shared/utils/file-response';

const DAY_MS = 24 * 60 * 60 * 1000;
const DATE_VALUE_FORMAT = 'yyyy-MM-dd';

function onRealChange<T>(control: FormControl<T>) {
    return control.valueChanges.pipe(startWith(control.value), distinctUntilChanged(), skip(1));
}

// Nhật ký mở tệp lưu trữ (chỉ đọc), mặc định 30 ngày gần nhất; Xuất Excel dùng đúng bộ lọc đang chọn
@Component({
    selector: 'app-access-log-list',
    imports: [SharedImports, DataTable, PageHeader, AppSelectComponent, AppCalendarComponent, IconFieldModule, InputIconModule],
    templateUrl: './access-log-list.component.html',
})
export class AccessLogListComponent extends BaseComponent {
    private readonly _accessLogService = inject(AccessLogService);
    private readonly _destroyRef = inject(DestroyRef);
    private readonly _locale = inject(LOCALE_ID);
    private _loadSubscription?: Subscription;

    readonly breadcrumbs: MenuItem[] = [{ label: 'Khai thác' }, { label: 'Nhật ký truy cập' }];
    readonly actions = ACCESS_LOG_ACTIONS;

    fromDate = new FormControl<string | null>(formatDate(Date.now() - ACCESS_LOG_DEFAULT_RANGE_DAYS * DAY_MS, DATE_VALUE_FORMAT, this._locale));
    toDate = new FormControl<string | null>(formatDate(Date.now(), DATE_VALUE_FORMAT, this._locale));
    userId = new FormControl<string | null>(null);
    action = new FormControl<number | null>(null);
    fileCode = new FormControl('', { nonNullable: true });
    users: IAccessLogUser[] = [];
    logs: IViewAccessLog[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = ACCESS_LOG_PAGE_SIZE;
    override totalRecords = 0;
    exporting = false;

    readonly columns: IColumn<IViewAccessLog>[] = [
        { header: 'Thời điểm', field: 'createdDate', cellViewType: CellViewTypes.DATE, dateFormat: 'dd/MM/yyyy HH:mm:ss', headerContainerStyle: 'width: 180px' },
        { header: 'Người', field: 'userName' },
        { header: 'Hành động', field: 'actionName' },
        { header: 'Mã hồ sơ', field: 'fileCode' },
        { header: 'Văn bản', field: 'docIdSuffix', headerContainerStyle: 'width: 110px' },
        { header: 'Địa chỉ IP', field: 'ipAddress', headerContainerStyle: 'width: 150px' },
    ];

    override ngOnInit(): void {
        // Ô ngày / ô chọn tự phát lại giá trị đang có lúc mở màn: chỉ nạp lại khi giá trị thật sự đổi
        merge(onRealChange(this.fromDate), onRealChange(this.toDate), onRealChange(this.userId), onRealChange(this.action))
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.search());
        this.fileCode.valueChanges
            .pipe(debounceTime(400), distinctUntilChanged(), takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.search());
        this._accessLogService
            .findUsers()
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) this.users = res.data;
            });
        this.load();
    }

    load() {
        // Huỷ lượt nạp đang chạy: lượt cũ trả về sau không được đè kết quả lọc mới
        this._loadSubscription?.unsubscribe();
        this.loading = true;
        this._loadSubscription = this._accessLogService
            .findPaging({ pageNumber: this.pageNumber, pageSize: this.pageSize, ...this.filter() })
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) {
                    this.logs = [...res.data.items];
                    this.totalRecords = res.data.totalItems;
                }
            });
    }

    export() {
        this.exporting = true;
        this._accessLogService
            .export(this.filter())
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
                Utils.makeDownload(response, this._accessLogService.api);
            });
    }

    onPageChange(event: PaginatorState) {
        this.pageNumber = (event.page ?? 0) + 1;
        this.pageSize = event.rows ?? this.pageSize;
        this.load();
    }

    search() {
        this.pageNumber = this.START_PAGE_NUMBER;
        this.load();
    }

    private filter(): Omit<IFindPagingAccessLog, 'pageNumber' | 'pageSize'> {
        const fileCode = this.fileCode.value.trim();
        return {
            ...(this.fromDate.value ? { fromDate: this.fromDate.value } : {}),
            ...(this.toDate.value ? { toDate: this.toDate.value } : {}),
            ...(this.userId.value ? { userId: this.userId.value } : {}),
            ...(this.action.value !== null ? { action: this.action.value } : {}),
            ...(fileCode ? { fileCode } : {}),
        };
    }
}
