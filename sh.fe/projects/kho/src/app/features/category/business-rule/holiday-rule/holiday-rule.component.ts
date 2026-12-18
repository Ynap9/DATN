import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { BaseComponent, CellViewTypes, DataTable, IColumn, ITableEvent, SharedImports, TableEventTypes } from '@app/ui';
import { finalize } from 'rxjs';
import { IHolidaySetting, IViewHolidayRule } from '@/models/holiday.model';
import { HolidayService } from '@/services/holiday.service';
import { SharedService } from '@/services/shared.service';
import { HOLIDAY_CALENDAR_TYPES } from '@/shared/constants/category.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { HolidayRuleFormDialogComponent } from '../holiday-rule-form-dialog/holiday-rule-form-dialog.component';
import { HolidaySettingDialogComponent } from '../holiday-setting-dialog/holiday-setting-dialog.component';

type HolidayRuleRow = IViewHolidayRule & { calendarText: string; dateText: string };

const RULE_ACTIONS = {
    EDIT: 'edit',
} as const;

const CENTER = 'text-align: center';

// Quy tắc ngày lễ theo luật là dữ liệu cấu hình: luật đổi thì sửa ở đây, Sinh lại lịch năm Dự kiến mới áp. Bên dưới là thẻ Sinh lịch tự động
@Component({
    selector: 'app-holiday-rule',
    imports: [SharedImports, DataTable],
    templateUrl: './holiday-rule.component.html',
})
export class HolidayRuleComponent extends BaseComponent {
    private readonly _holidayService = inject(HolidayService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly canUpdate = this._sharedService.isGranted(PermissionConstants.FUNCTION_RULE_UPDATE);

    rows: HolidayRuleRow[] = [];
    setting: IHolidaySetting | null = null;

    readonly columns: IColumn<HolidayRuleRow>[] = [
        { header: 'Tên ngày lễ', field: 'name', cellStyle: 'white-space: nowrap' },
        { header: 'Lịch', field: 'calendarText', headerContainerStyle: 'width: 80px; text-align: center', cellStyle: CENTER },
        { header: 'Ngày', field: 'dateText', headerContainerStyle: 'width: 80px; text-align: center', cellStyle: CENTER },
        { header: 'Số ngày', field: 'dayCount', headerContainerStyle: 'width: 90px; text-align: center', cellStyle: CENTER },
        { header: 'Áp dụng từ', field: 'fromYear', headerContainerStyle: 'width: 110px; text-align: center', cellStyle: CENTER },
        { header: 'Ghi chú', field: 'note', cellStyle: 'color: var(--app-muted)', headerContainerStyle: 'min-width: 14rem' },
        {
            header: 'Bật',
            field: 'isActive',
            cellViewType: CellViewTypes.SWITCH,
            disabled: () => !this.canUpdate,
            headerContainerStyle: 'width: 70px; text-align: center',
            cellStyle: CENTER,
        },
        ...(this.canUpdate
            ? [
                  {
                      header: 'Thao tác',
                      cellViewType: CellViewTypes.ACTIONS,
                      headerContainerStyle: 'width: 100px; text-align: center',
                      actions: [{ type: RULE_ACTIONS.EDIT, label: 'Sửa', icon: 'pi pi-pencil' }],
                  },
              ]
            : []),
    ];

    override ngOnInit(): void {
        this.loadRules();
        this.loadSetting();
    }

    loadRules() {
        this.loading = true;
        this._holidayService
            .findRules()
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.rows = res.data.map((rule) => ({
                    ...rule,
                    calendarText: HOLIDAY_CALENDAR_TYPES.find((type) => type.value === rule.calendarType)?.label ?? '',
                    dateText: `${this.pad(rule.day)}/${this.pad(rule.month)}`,
                }));
            });
    }

    loadSetting() {
        this._holidayService
            .findSettings()
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) this.setting = res.data;
            });
    }

    openForm(rule?: IViewHolidayRule) {
        this._dialogService
            .open(HolidayRuleFormDialogComponent, {
                header: rule ? 'Sửa quy tắc ngày lễ' : 'Thêm quy tắc ngày lễ',
                width: '36rem',
                modal: true,
                closable: true,
                data: { rule },
            })
            ?.onClose.subscribe((changed) => changed && this.loadRules());
    }

    openSetting() {
        this._dialogService
            .open(HolidaySettingDialogComponent, {
                header: 'Sinh lịch tự động',
                width: '32rem',
                modal: true,
                closable: true,
                data: { setting: this.setting },
            })
            ?.onClose.subscribe((changed) => changed && this.loadSetting());
    }

    onAction(event: ITableEvent<HolidayRuleRow>) {
        const rule = event.row;
        if (!rule || !this.canUpdate) return;
        if (event.type === RULE_ACTIONS.EDIT) {
            this.openForm(rule);
        } else if (event.type === TableEventTypes.CELL_CLICK && event.field === 'isActive') {
            this.toggleActive(rule);
        }
    }

    // Bật / tắt lưu ngay; lịch đã sinh không đổi theo, Sinh lại năm Dự kiến mới áp
    private toggleActive(rule: HolidayRuleRow) {
        const { id, calendarText, dateText, ...body } = rule;
        this._holidayService
            .updateRule(id, { ...body, isActive: !rule.isActive })
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                const message = rule.isActive ? `Đã tắt quy tắc ${rule.name}` : `Đã bật quy tắc ${rule.name}`;
                this.isResponseSucceed(res, true, message);
                this.loadRules();
            });
    }

    private pad(value: number) {
        return String(value).padStart(2, '0');
    }
}
