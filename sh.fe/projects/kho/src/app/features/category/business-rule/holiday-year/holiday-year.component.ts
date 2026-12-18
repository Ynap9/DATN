import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { AppSelectComponent, BaseComponent, IBaseResponse, CellViewTypes, DataTable, IColumn, ITableBadge, ITableEvent, SharedImports, StatusBadge, Utils } from '@app/ui';
import { finalize, Observable } from 'rxjs';
import { IViewHoliday, IViewHolidayYear } from '@/models/holiday.model';
import { HolidayService } from '@/services/holiday.service';
import { SharedService } from '@/services/shared.service';
import { HOLIDAY_KINDS, HOLIDAY_SOURCES, HOLIDAY_YEAR_RANGE, HOLIDAY_YEAR_STATUS, HOLIDAY_YEAR_STATUSES } from '@/shared/constants/category.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { HolidayFormDialogComponent } from '../holiday-form-dialog/holiday-form-dialog.component';

type HolidayRow = IViewHoliday & { fromText: string; toText: string };

const HOLIDAY_ACTIONS = {
    EDIT: 'edit',
    DELETE: 'delete',
} as const;

const CENTER = 'text-align: center';

function badgeOf(list: { value: number; label: string; tone: ITableBadge['tone'] }[], value: number): ITableBadge {
    const item = list.find((option) => option.value === value);
    return { label: item?.label ?? String(value), tone: item?.tone ?? 'gray' };
}

// Lịch nghỉ một năm: job sinh lịch Dự kiến, quản trị đối chiếu thông báo Bộ Nội vụ, sửa / thêm dòng rồi Xác nhận.
// Đã xác nhận thì không sinh lại nhưng vẫn thêm / sửa / xoá dòng được
@Component({
    selector: 'app-holiday-year',
    imports: [SharedImports, DataTable, AppSelectComponent, StatusBadge],
    templateUrl: './holiday-year.component.html',
})
export class HolidayYearComponent extends BaseComponent {
    private readonly _holidayService = inject(HolidayService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly canUpdate = this._sharedService.isGranted(PermissionConstants.FUNCTION_RULE_UPDATE);
    readonly yearOptions = this.buildYearOptions();

    year = new FormControl<number>(new Date().getFullYear(), { nonNullable: true });
    holidayYear: IViewHolidayYear | null = null;
    rows: HolidayRow[] = [];
    working = false;

    readonly columns: IColumn<HolidayRow>[] = [
        { header: 'Từ ngày', field: 'fromText', cellStyle: 'white-space: nowrap', headerContainerStyle: 'width: 120px' },
        { header: 'Đến ngày', field: 'toText', cellStyle: 'white-space: nowrap', headerContainerStyle: 'width: 120px' },
        { header: 'Số ngày', field: 'dayCount', headerContainerStyle: 'width: 90px; text-align: center', cellStyle: CENTER },
        { header: 'Tên', field: 'name' },
        { header: 'Loại', field: 'kind', cellViewType: CellViewTypes.BADGE, badge: (row) => badgeOf(HOLIDAY_KINDS, row.kind), headerContainerStyle: CENTER, cellStyle: CENTER },
        { header: 'Nguồn', field: 'source', cellViewType: CellViewTypes.BADGE, badge: (row) => badgeOf(HOLIDAY_SOURCES, row.source), headerContainerStyle: CENTER, cellStyle: CENTER },
        ...(this.canUpdate
            ? [
                  {
                      header: 'Thao tác',
                      cellViewType: CellViewTypes.ACTIONS,
                      headerContainerStyle: 'width: 100px; text-align: center',
                      actions: [
                          { type: HOLIDAY_ACTIONS.EDIT, label: 'Sửa', icon: 'pi pi-pencil' },
                          { type: HOLIDAY_ACTIONS.DELETE, label: 'Xoá', icon: 'pi pi-trash', severity: 'danger' as const },
                      ],
                  },
              ]
            : []),
    ];

    get hasCalendar() {
        return !!this.holidayYear?.status;
    }

    get isDraft() {
        return this.holidayYear?.status === HOLIDAY_YEAR_STATUS.DRAFT;
    }

    get statusBadge(): ITableBadge | null {
        return this.holidayYear?.status ? badgeOf(HOLIDAY_YEAR_STATUSES, this.holidayYear.status) : null;
    }

    get generatedText() {
        return Utils.formatDateView(this.holidayYear?.generatedDate);
    }

    get confirmedText() {
        return Utils.formatDateView(this.holidayYear?.confirmedDate);
    }

    override ngOnInit(): void {
        this.year.valueChanges.pipe(takeUntilDestroyed(this._destroyRef)).subscribe(() => this.load());
        this.load();
    }

    load() {
        const year = this.year.value;
        this.loading = true;
        this._holidayService
            .findYear(year)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                // Đổi năm nhanh thì bỏ kết quả của năm cũ về muộn
                if (year !== this.year.value || !this.isResponseSucceed(res)) return;
                this.holidayYear = res.data;
                this.rows = res.data.items.map((item) => ({
                    ...item,
                    fromText: Utils.formatDateView(item.fromDate),
                    toText: Utils.formatDateView(item.toDate),
                }));
            });
    }

    // Sinh lần đầu không cần hỏi; sinh lại thì bỏ các dòng Tự sinh cũ nên hỏi trước
    generate() {
        const year = this.year.value;
        if (!this.hasCalendar) {
            this.run(this._holidayService.generate(year), `Đã sinh lịch nghỉ ${year}`);
            return;
        }
        this.confirmAction(
            {
                header: `Sinh lại lịch ${year}?`,
                message: 'Các dòng Tự sinh được sinh lại theo quy tắc ngày lễ hiện tại; dòng Sửa tay và Thêm tay giữ nguyên.',
            },
            () => this.run(this._holidayService.generate(year), `Đã sinh lại lịch nghỉ ${year}`),
        );
    }

    confirmYear() {
        const year = this.year.value;
        this.confirmAction(
            {
                header: `Xác nhận lịch ${year}?`,
                message: `Lịch ${year} đã đối chiếu thông báo của Bộ Nội vụ. Sau khi xác nhận không sinh lại được, vẫn thêm / sửa / xoá từng dòng được.`,
            },
            () => this.run(this._holidayService.confirm(year), `Đã xác nhận lịch nghỉ ${year}`),
        );
    }

    openForm(holiday?: HolidayRow) {
        this._dialogService
            .open(HolidayFormDialogComponent, {
                header: holiday ? 'Sửa ngày nghỉ' : `Thêm ngày nghỉ ${this.year.value}`,
                width: '34rem',
                modal: true,
                closable: true,
                data: { year: this.year.value, holiday },
            })
            ?.onClose.subscribe((changed) => changed && this.load());
    }

    onAction(event: ITableEvent<HolidayRow>) {
        const holiday = event.row;
        if (!holiday) return;
        if (event.type === HOLIDAY_ACTIONS.EDIT) {
            this.openForm(holiday);
        } else if (event.type === HOLIDAY_ACTIONS.DELETE) {
            this.confirmDelete(
                { header: 'Xoá ngày nghỉ', message: `Xoá "${holiday.name}" (${holiday.fromText} – ${holiday.toText}) khỏi lịch ${this.year.value}?`, acceptLabel: 'Xoá' },
                () => this.run(this._holidayService.delete(holiday.id), 'Đã xoá ngày nghỉ'),
            );
        }
    }

    private run(request: Observable<IBaseResponse>, successMessage: string) {
        this.working = true;
        request
            .pipe(
                finalize(() => (this.working = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, successMessage)) this.load();
            });
    }

    private buildYearOptions() {
        const current = new Date().getFullYear();
        const years: { label: string; value: number }[] = [];
        for (let year = current - HOLIDAY_YEAR_RANGE.BEFORE; year <= current + HOLIDAY_YEAR_RANGE.AFTER; year++) {
            years.push({ label: `Năm ${year}`, value: year });
        }
        return years;
    }
}
