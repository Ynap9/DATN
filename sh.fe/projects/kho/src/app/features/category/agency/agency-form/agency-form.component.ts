import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ValidationErrors, Validators } from '@angular/forms';
import { AppInputTextComponent, BaseComponent, SharedImports } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { ICreateAgency } from '@/models/agency.model';
import { AgencyService } from '@/services/agency.service';
import { AGENCY_CODE_PATTERN, AGENCY_MAX_LENGTH } from '@/shared/constants/category.constants';

// Ô nhập chung chỉ hiện câu ở lỗi errorMessage nên lỗi mẫu mã phải mang câu theo
function agencyCodeValidator(control: AbstractControl<string>): ValidationErrors | null {
    return !control.value || AGENCY_CODE_PATTERN.test(control.value) ? null : { errorMessage: 'Mã định danh không đúng dạng, ví dụ H49.64.33' };
}

// Thêm cơ quan nộp, hoặc sửa cơ quan có sẵn (tải chi tiết theo id); mã định danh / ký hiệu khoá khi cơ quan đã có lần nộp
@Component({
    selector: 'app-agency-form',
    imports: [SharedImports, AppInputTextComponent],
    templateUrl: './agency-form.component.html',
})
export class AgencyFormComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _agencyService = inject(AgencyService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly agencyId: number | undefined = this._config.data?.agencyId;
    readonly maxLength = AGENCY_MAX_LENGTH;

    submitting = false;

    override form = new FormGroup({
        code: new FormControl('', { nonNullable: true, validators: [Validators.required, agencyCodeValidator] }),
        name: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
        shortName: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
        parentName: new FormControl('', { nonNullable: true }),
        address: new FormControl('', { nonNullable: true }),
        contactName: new FormControl('', { nonNullable: true }),
        phone: new FormControl('', { nonNullable: true }),
        email: new FormControl('', { nonNullable: true, validators: [Validators.email] }),
        note: new FormControl('', { nonNullable: true }),
    });

    override ngOnInit(): void {
        // Mã định danh viết hoa ngay khi gõ để khớp mẫu của BE
        this.form.controls.code.valueChanges.pipe(takeUntilDestroyed(this._destroyRef)).subscribe((code) => {
            const upper = code.toUpperCase();
            if (upper !== code) {
                this.form.controls.code.setValue(upper, { emitEvent: false });
            }
        });
        if (!this.agencyId) return;

        this.loading = true;
        this._agencyService
            .findById(this.agencyId)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) {
                    this._ref.close(false);
                    return;
                }
                const agency = res.data;
                this.form.patchValue({
                    code: agency.code,
                    name: agency.name,
                    shortName: agency.shortName,
                    parentName: agency.parentName ?? '',
                    address: agency.address ?? '',
                    contactName: agency.contactName ?? '',
                    phone: agency.phone ?? '',
                    email: agency.email ?? '',
                    note: agency.note ?? '',
                });
                if (agency.hasAccession) {
                    this.form.controls.code.disable();
                    this.form.controls.shortName.disable();
                }
            });
    }

    close() {
        this._ref.close(false);
    }

    onSubmit() {
        if (this.isFormInvalid()) return;

        const value = this.form.getRawValue();
        const body: ICreateAgency = {
            code: value.code.trim(),
            name: value.name.trim(),
            shortName: value.shortName.trim(),
            parentName: value.parentName.trim() || null,
            address: value.address.trim() || null,
            contactName: value.contactName.trim() || null,
            phone: value.phone.trim() || null,
            email: value.email.trim() || null,
            note: value.note.trim() || null,
        };
        const request = this.agencyId ? this._agencyService.update({ id: this.agencyId, ...body }) : this._agencyService.create(body);

        this.submitting = true;
        request
            .pipe(
                finalize(() => (this.submitting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, this.agencyId ? 'Đã cập nhật cơ quan nộp' : 'Đã thêm cơ quan nộp')) {
                    this._ref.close(true);
                }
            });
    }
}
