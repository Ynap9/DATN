import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { AppInputTextComponent, AppSelectComponent, BaseComponent, SharedImports } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { IDisposalExtendForm, IDisposalListItem } from '@/models/disposal-list.model';
import { DisposalListService } from '@/services/disposal-list.service';
import { DISPOSAL_LEVEL, DISPOSAL_MAX_LENGTH } from '@/shared/constants/disposal.constants';

const DATE_PLACEHOLDER = 'dd/mm/yyyy';
// Khớp PackageSchemaFieldConst.DATA_TYPE_DATE của BE
const DATA_TYPE_DATE = 3;

// Gia hạn = đánh giá lại dòng hết hạn: chọn thời hạn dài hơn, lý do bắt buộc. Hồ sơ về Đang lưu, thời hạn mới vào Lịch sử sửa và dựng lại AIP;
// hồ sơ cũ thiếu trường bắt buộc thì điền ngay trong hộp này, văn bản thiếu thì phải sửa văn bản trước. Đóng trả true khi đã gia hạn
@Component({
    selector: 'app-disposal-extend-dialog',
    imports: [SharedImports, AppSelectComponent, AppInputTextComponent],
    template: `
        @if (data) {
            <form [formGroup]="form" (ngSubmit)="onSubmit()">
                <div class="mb-4 text-sm text-muted-color">{{ data.code }} · {{ data.title }}</div>
                <div class="flex flex-col gap-4">
                    <div>
                        <div class="mb-1 text-sm font-medium">Thời hạn hiện tại</div>
                        <div class="text-sm">
                            {{ data.maintenance }} · {{ data.maintenanceName || data.maintenance }}
                            @if (data.expiryYear) { (hết năm {{ data.expiryYear }}) }
                        </div>
                    </div>
                    <app-select label="Thời hạn mới" formControlName="maintenance" [options]="maintenanceOptions" optionLabel="label" optionValue="code"
                        [required]="true" />
                    @for (field of isDocument ? [] : data.missingFields; track field.element) {
                        @if (field.options.length) {
                            <app-select [label]="field.label" [formControlName]="field.element" [options]="fieldOptions[field.element]" optionLabel="label"
                                optionValue="code" [required]="true" />
                        } @else {
                            <app-input-text [label]="field.label" [formControlName]="field.element" [required]="true"
                                [placeholder]="field.dataType === dateType ? datePlaceholder : ''" />
                        }
                    }
                    <app-input-text label="Lý do" formControlName="reason" [required]="true" [maxlength]="'' + maxLength.REASON" [textarea]="true" [rows]="3" />
                </div>
                @if (data.missingFields.length) {
                    <p class="mb-0 mt-3 text-sm text-[var(--app-amber)]">
                        {{ isDocument ? 'Văn bản còn thiếu trường bắt buộc: ' + missingLabels + '. Sửa văn bản trong Dữ liệu lưu trữ trước rồi gia hạn.'
                            : 'Hồ sơ còn thiếu trường bắt buộc, điền đủ để gia hạn.' }}
                    </p>
                }
                <p class="mb-0 mt-3 text-sm text-muted-color">{{ hint }}</p>
                <div class="mt-6 flex justify-end gap-2">
                    <p-button label="Hủy" severity="secondary" [outlined]="true" (onClick)="close()" />
                    <p-button type="submit" label="Gia hạn" [loading]="saving" [disabled]="!maintenanceOptions.length || (isDocument && !!data.missingFields.length)" />
                </div>
            </form>
        } @else {
            <div class="py-6 text-center text-muted-color"><i class="pi pi-spin pi-spinner"></i></div>
        }
    `,
})
export class DisposalExtendDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _disposalListService = inject(DisposalListService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly item: IDisposalListItem = this._config.data.item;
    readonly maxLength = DISPOSAL_MAX_LENGTH;
    readonly dateType = DATA_TYPE_DATE;
    readonly datePlaceholder = DATE_PLACEHOLDER;

    data: IDisposalExtendForm | null = null;
    maintenanceOptions: { code: string; label: string }[] = [];
    fieldOptions: Record<string, { code: string; label: string }[]> = {};
    saving = false;

    override form = new FormGroup<Record<string, FormControl<string>>>({
        maintenance: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
        reason: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    });

    get isDocument() {
        return this.data?.level === DISPOSAL_LEVEL.DOCUMENT;
    }

    get missingLabels() {
        return this.data?.missingFields.map((field) => field.label).join(', ');
    }

    get hint() {
        return this.isDocument
            ? 'Thời hạn mới của tài liệu ghi vào Lịch sử sửa, không dài hơn thời hạn hồ sơ. Không gia hạn thì tài liệu nằm trong danh mục chờ Hội đồng xét huỷ.'
            : 'Hồ sơ về Đang lưu, thời hạn mới ghi vào Lịch sử sửa và dựng lại AIP. Không gia hạn thì hồ sơ nằm trong danh mục chờ Hội đồng xét huỷ.';
    }

    override ngOnInit(): void {
        this._disposalListService
            .findExtendForm(this.item.id)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) {
                    this._ref.close(false);
                    return;
                }
                this.maintenanceOptions = res.data.maintenanceOptions.map((option) => ({ code: option.code, label: `${option.code} · ${option.name}` }));
                for (const field of res.data.level === DISPOSAL_LEVEL.DOCUMENT ? [] : res.data.missingFields) {
                    this.form.addControl(field.element, new FormControl('', { nonNullable: true, validators: [Validators.required] }));
                    this.fieldOptions[field.element] = field.options.map((option) => ({ code: option.code, label: `${option.code} · ${option.name}` }));
                }
                this.data = res.data;
            });
    }

    close() {
        this._ref.close(false);
    }

    onSubmit() {
        if (!this.data || this.isFormInvalid()) return;
        const value = this.form.getRawValue();
        const values: Record<string, string> = {};
        for (const field of this.data.missingFields) values[field.element] = value[field.element].trim();
        this.saving = true;
        this._disposalListService
            .extend(this.item.id, { maintenance: value['maintenance'], reason: value['reason'].trim(), values })
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã gia hạn')) this._ref.close(true);
            });
    }
}
