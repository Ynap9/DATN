import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ValidationErrors, Validators } from '@angular/forms';
import { AppInputTextComponent, AppMultiSelectComponent, AppSelectComponent, BaseComponent, SharedImports } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize, forkJoin, of } from 'rxjs';
import { IAgencySelect } from '@/models/agency.model';
import { ISaveFonds, IViewFondsDetail } from '@/models/fonds.model';
import { AgencyService } from '@/services/agency.service';
import { FondsService } from '@/services/fonds.service';
import {
    FONDS_CLASSIFICATION_TYPES,
    FONDS_CODE_PATTERN,
    FONDS_LANGUAGE_SEPARATOR,
    FONDS_MAX_LENGTH,
    FONDS_TYPE,
    FONDS_TYPES,
} from '@/shared/constants/archive.constants';

// Ô nhập chung chỉ hiện câu ở lỗi errorMessage nên lỗi mẫu mã phải mang câu theo
function fondsCodeValidator(control: AbstractControl<string>): ValidationErrors | null {
    return !control.value || FONDS_CODE_PATTERN.test(control.value.trim()) ? null : { errorMessage: 'Chữ hoa, số, gạch dưới, ví dụ P_KHCN' };
}

const RISK_RECOVERY_OPTIONS = [
    { label: 'Có', value: true },
    { label: 'Không', value: false },
];

// Thêm / sửa phông. Cơ quan hình thành bắt buộc trừ Sưu tập; thêm mới chỉ chọn cơ quan Đang hoạt động, sửa thì tải cả cơ quan
// Ngừng nộp để phông cũ hiện đúng. Kiểu phân loại chọn khi thêm, khi sửa chỉ xem (đổi ở tab Phương án phân loại). Mã khoá khi đã có lần nộp
@Component({
    selector: 'app-fonds-form-dialog',
    imports: [SharedImports, AppInputTextComponent, AppSelectComponent, AppMultiSelectComponent],
    templateUrl: './fonds-form-dialog.component.html',
})
export class FondsFormDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _fondsService = inject(FondsService);
    private readonly _agencyService = inject(AgencyService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly fondsId: number | undefined = this._config.data?.fondsId;
    readonly types = FONDS_TYPES;
    readonly classificationTypes = FONDS_CLASSIFICATION_TYPES;
    readonly riskRecoveryOptions = RISK_RECOVERY_OPTIONS;
    readonly maxLength = FONDS_MAX_LENGTH;

    agencies: (IAgencySelect & { label: string })[] = [];
    languages: { label: string; value: string }[] = [];
    hasAccession = false;
    submitting = false;

    override form = new FormGroup({
        code: new FormControl('', { nonNullable: true, validators: [Validators.required, fondsCodeValidator] }),
        name: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
        type: new FormControl<number>(FONDS_TYPE.FONDS, { nonNullable: true, validators: [Validators.required] }),
        agencyId: new FormControl<number | null>(null, Validators.required),
        classificationType: new FormControl<number | null>(null, Validators.required),
        language: new FormControl<string[]>([], { nonNullable: true }),
        riskRecovery: new FormControl(false, { nonNullable: true }),
        note: new FormControl('', { nonNullable: true }),
    });

    get isCollection() {
        return this.form.controls.type.value === FONDS_TYPE.COLLECTION;
    }

    override ngOnInit(): void {
        if (this.fondsId) this.form.controls.classificationType.disable();
        this.form.controls.type.valueChanges.pipe(takeUntilDestroyed(this._destroyRef)).subscribe(() => this.toggleAgency());

        this.loading = true;
        forkJoin({
            agencies: this._agencyService.findForSelect(!!this.fondsId),
            languages: this._fondsService.findLanguages(),
            fonds: this.fondsId ? this._fondsService.findById(this.fondsId) : of(null),
        })
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe(({ agencies, languages, fonds }) => {
                if (this.isResponseSucceed(agencies)) {
                    this.agencies = agencies.data.map((agency) => ({ ...agency, label: `${agency.code} · ${agency.name}` }));
                }
                if (this.isResponseSucceed(languages)) {
                    this.languages = languages.data.map((language) => ({ label: `${language.code} · ${language.name}`, value: language.code }));
                }
                if (fonds) {
                    if (!this.isResponseSucceed(fonds)) {
                        this._ref.close(false);
                        return;
                    }
                    this.fill(fonds.data);
                }
                this.toggleAgency();
            });
    }

    close() {
        this._ref.close(false);
    }

    onSubmit() {
        if (this.isFormInvalid()) return;

        const value = this.form.getRawValue();
        const body: ISaveFonds = {
            code: value.code.trim(),
            name: value.name.trim(),
            type: value.type,
            agencyId: this.isCollection ? null : value.agencyId,
            language: value.language.length ? value.language.join(FONDS_LANGUAGE_SEPARATOR) : null,
            riskRecovery: value.riskRecovery,
            note: value.note.trim() || null,
        };

        this.submitting = true;
        if (this.fondsId) {
            this._fondsService
                .update(this.fondsId, body)
                .pipe(
                    finalize(() => (this.submitting = false)),
                    takeUntilDestroyed(this._destroyRef),
                )
                .subscribe((res) => {
                    if (this.isResponseSucceed(res, true, 'Đã cập nhật phông')) this._ref.close(true);
                });
            return;
        }
        this._fondsService
            .create({ ...body, classificationType: value.classificationType! })
            .pipe(
                finalize(() => (this.submitting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã thêm phông')) this._ref.close(res.data);
            });
    }

    private fill(fonds: IViewFondsDetail) {
        this.hasAccession = fonds.hasAccession;
        this.form.patchValue({
            code: fonds.code,
            name: fonds.name,
            type: fonds.type,
            agencyId: fonds.agencyId,
            classificationType: fonds.classificationType,
            language: fonds.language ? fonds.language.split(FONDS_LANGUAGE_SEPARATOR).map((code) => code.trim()).filter(Boolean) : [],
            riskRecovery: fonds.riskRecovery,
            note: fonds.note ?? '',
        });
        // Lần nộp đã ghi phải giữ đúng cơ quan nộp là cơ quan hình thành
        if (fonds.hasAccession) {
            this.form.controls.code.disable();
            this.form.controls.type.disable({ emitEvent: false });
            this.form.controls.agencyId.disable({ emitEvent: false });
        }
    }

    // Sưu tập không có cơ quan hình thành: tắt ô và bỏ giá trị để không chặn Lưu
    private toggleAgency() {
        const control = this.form.controls.agencyId;
        if (this.isCollection) {
            control.setValue(null, { emitEvent: false });
            control.disable({ emitEvent: false });
        } else if (!this.hasAccession) {
            control.enable({ emitEvent: false });
        }
    }
}
