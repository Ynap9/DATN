import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { AppSelectComponent, BaseComponent, CellViewTypes, DataTable, IColumn, ITableEvent, SharedImports } from '@app/ui';
import { debounceTime, distinctUntilChanged, finalize } from 'rxjs';
import { IFindBusinessRule, IViewBusinessRule } from '@/models/business-rule.model';
import { BusinessRuleService } from '@/services/business-rule.service';
import { SharedService } from '@/services/shared.service';
import { BUSINESS_RULE_GROUPS, BUSINESS_RULE_RATIO_CODES } from '@/shared/constants/category.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { BUSINESS_RULE_ROW_ACTIONS, BusinessRuleRow, BusinessRuleValueCellComponent } from './business-rule-value-cell.component';

const SEARCH_DEBOUNCE_MS = 400;

// Số thập phân hiện dấu phẩy (0,35), số nguyên không thêm phần lẻ
const VALUE_FORMAT = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 4, useGrouping: false });

// Tab Hạn và giới hạn: lọc theo nhóm + tìm, sửa giá trị từng dòng ngay trên bảng (BE ghi nhật ký cũ → mới)
@Component({
    selector: 'app-business-rule-list',
    imports: [SharedImports, DataTable, AppSelectComponent],
    templateUrl: './business-rule-list.component.html',
})
export class BusinessRuleListComponent extends BaseComponent {
    private readonly _businessRuleService = inject(BusinessRuleService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly canUpdate = this._sharedService.isGranted(PermissionConstants.FUNCTION_RULE_UPDATE);
    readonly groupOptions = BUSINESS_RULE_GROUPS;

    group = new FormControl<string | null>(null);
    keyword = new FormControl('', { nonNullable: true });
    rows: BusinessRuleRow[] = [];

    readonly columns: IColumn<BusinessRuleRow>[] = [
        { header: 'Nhóm', field: 'groupName', cellStyle: 'white-space: nowrap', headerContainerStyle: 'width: 120px' },
        { header: 'Quy tắc', field: 'name' },
        { header: 'Giá trị', field: 'value', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: BusinessRuleValueCellComponent, headerContainerStyle: 'width: 260px' },
        { header: 'Căn cứ', field: 'basis', cellStyle: 'white-space: nowrap', headerContainerStyle: 'width: 140px' },
        ...(this.canUpdate
            ? [
                  {
                      header: 'Thao tác',
                      cellViewType: CellViewTypes.ACTIONS,
                      headerContainerStyle: 'width: 100px; text-align: center',
                      actions: [{ type: BUSINESS_RULE_ROW_ACTIONS.EDIT, label: 'Sửa', icon: 'pi pi-pencil', visible: (row: BusinessRuleRow) => !row.editing }],
                  },
              ]
            : []),
    ];

    override ngOnInit(): void {
        this.group.valueChanges.pipe(takeUntilDestroyed(this._destroyRef)).subscribe(() => this.load());
        this.keyword.valueChanges
            .pipe(debounceTime(SEARCH_DEBOUNCE_MS), distinctUntilChanged(), takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.load());
        this.load();
    }

    load() {
        const query: IFindBusinessRule = {};
        if (this.group.value) query.group = this.group.value;
        const keyword = this.keyword.value.trim();
        if (keyword) query.keyword = keyword;

        this.loading = true;
        this._businessRuleService
            .find(query)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) this.rows = res.data.map((rule) => this.toRow(rule));
            });
    }

    onAction(event: ITableEvent<BusinessRuleRow>) {
        const row = event.row;
        if (!row) return;
        switch (event.type) {
            case BUSINESS_RULE_ROW_ACTIONS.EDIT:
                // Mỗi lần chỉ sửa một dòng; dòng khác đang sửa dở thì bỏ
                this.rows.filter((other) => other.editing && other !== row).forEach((other) => this.cancel(other));
                row.draft = row.value;
                row.editing = true;
                break;
            case BUSINESS_RULE_ROW_ACTIONS.CANCEL:
                this.cancel(row);
                break;
            case BUSINESS_RULE_ROW_ACTIONS.SAVE:
                this.save(row);
                break;
        }
    }

    private save(row: BusinessRuleRow) {
        if (row.draft === null || row.draft === undefined) {
            this.messageWarning('Nhập giá trị quy tắc');
            return;
        }
        if (row.draft === row.value) {
            this.cancel(row);
            return;
        }
        row.saving = true;
        this._businessRuleService
            .updateValue(row.id, row.draft)
            .pipe(
                finalize(() => (row.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã lưu giá trị quy tắc')) {
                    row.value = row.draft;
                    row.valueText = this.valueText(row.value);
                    row.editing = false;
                }
            });
    }

    private cancel(row: BusinessRuleRow) {
        row.editing = false;
        row.draft = row.value;
    }

    private toRow(rule: IViewBusinessRule): BusinessRuleRow {
        return {
            ...rule,
            valueText: this.valueText(rule.value),
            isRatio: BUSINESS_RULE_RATIO_CODES.includes(rule.code),
            editing: false,
            draft: rule.value,
            saving: false,
        };
    }

    private valueText(value: number | null) {
        return value === null ? '—' : VALUE_FORMAT.format(value);
    }
}
