import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, ValidationErrors, ValidatorFn } from '@angular/forms';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { IViewPackageSessionResult } from '@/models/package-session.model';
import { PackageSessionService } from '@/services/package-session.service';
import { BaseComponent, SharedImports } from '@app/ui';
import {
    PACKAGE_ARCHIVE_MAX_LENGTH,
    PACKAGE_BUILD_ERROR_CODES,
    PACKAGE_FONDS_CODE_PATTERN,
    PACKAGE_SESSION_STATUS,
    PACKAGE_TYPE,
} from '@/shared/constants/package-session.constants';

export interface IPackageBuildDialogData {
    result: IViewPackageSessionResult;
}

const FONDS_CODE_REQUIRED_MESSAGE = 'Nhập mã phông';
const FONDS_CODE_MESSAGE = 'Mã phông chỉ gồm chữ, số, dấu - và _ (tối đa 50 ký tự)';
const ARCHIVE_PAIR_MESSAGE = 'Nhập cả mã và tên cơ quan lưu trữ, hoặc bỏ trống cả hai';
const ARCHIVE_LENGTH_MESSAGE = `Tối đa ${PACKAGE_ARCHIVE_MAX_LENGTH} ký tự`;

// Mã và tên cơ quan lưu trữ đi cặp: ô trống mà ô kia có giá trị thì báo lỗi tại ô trống
function archivePairValidator(otherName: string): ValidatorFn {
    return (control: AbstractControl): ValidationErrors | null => {
        const value = (control.value ?? '').trim();
        if (value.length > PACKAGE_ARCHIVE_MAX_LENGTH) return { errorMessage: ARCHIVE_LENGTH_MESSAGE };
        const other = (control.parent?.get(otherName)?.value ?? '').trim();
        return !value && other ? { errorMessage: ARCHIVE_PAIR_MESSAGE } : null;
    };
}

@Component({
    selector: 'app-package-build-dialog',
    // Ô nhập thường thay app-input-text: app-input-text là OnPush nên ô chưa chạm không hiện lỗi cặp cơ quan lưu trữ khi bấm Đóng gói
    imports: [SharedImports],
    templateUrl: './package-build-dialog.component.html',
})
export class PackageBuildDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _data: IPackageBuildDialogData = inject(DynamicDialogConfig).data;
    private readonly _packageSessionService = inject(PackageSessionService);
    private readonly _destroyRef = inject(DestroyRef);
    private readonly _fb = inject(FormBuilder);

    readonly warningCount = this._data.result.dossiers.filter((dossier) => dossier.status === PACKAGE_SESSION_STATUS.WARNING).length;
    readonly failedCodes = this._data.result.dossiers.filter((dossier) => dossier.status === PACKAGE_SESSION_STATUS.FAILED).map((dossier) => dossier.packageCode || dossier.folderName);
    readonly buildableCount = this._data.result.dossiers.length - this.failedCodes.length;
    // Mã đăng ký nộp chỉ ghi vào gói SIP
    readonly isSip = this._data.result.packageType === PACKAGE_TYPE.SIP_HOSO || this._data.result.packageType === PACKAGE_TYPE.SIP_TAILIEU;
    submitting = false;
    submitError = '';

    override ngOnInit(): void {
        const result = this._data.result;
        this.form = this._fb.group({
            fondsCode: [
                result.fondsCode ?? '',
                (control: AbstractControl) => {
                    const value = (control.value ?? '').trim();
                    if (!value) return { errorMessage: FONDS_CODE_REQUIRED_MESSAGE };
                    return PACKAGE_FONDS_CODE_PATTERN.test(value) ? null : { errorMessage: FONDS_CODE_MESSAGE };
                },
            ],
            archiveCode: [result.archiveCode ?? '', archivePairValidator('archiveName')],
            archiveName: [result.archiveName ?? '', archivePairValidator('archiveCode')],
            registrationCode: [result.registrationCode ?? ''],
        });
        // Đổi một ô cơ quan lưu trữ thì kiểm lại ô kia
        this.form.get('archiveCode')!.valueChanges.pipe(takeUntilDestroyed(this._destroyRef)).subscribe(() => this.form.get('archiveName')!.updateValueAndValidity({ emitEvent: false }));
        this.form.get('archiveName')!.valueChanges.pipe(takeUntilDestroyed(this._destroyRef)).subscribe(() => this.form.get('archiveCode')!.updateValueAndValidity({ emitEvent: false }));
    }

    fieldError(name: string): string | null {
        const control = this.form.get(name);
        return control?.touched ? (control.getError('errorMessage') ?? null) : null;
    }

    close() {
        this._ref.close();
    }

    onSubmit() {
        if (this.isFormInvalid()) return;
        const value = this.form.getRawValue();
        const archiveCode = (value.archiveCode ?? '').trim();
        const archiveName = (value.archiveName ?? '').trim();
        this.submitting = true;
        this.submitError = '';
        this._packageSessionService
            .build(this._data.result.id, {
                fondsCode: value.fondsCode.trim(),
                archiveCode: archiveCode || null,
                archiveName: archiveName || null,
                registrationCode: (value.registrationCode ?? '').trim() || null,
            })
            .pipe(
                finalize(() => (this.submitting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, false)) {
                    this._ref.close(res.data);
                    return;
                }
                if (PACKAGE_BUILD_ERROR_CODES.includes(res.code)) {
                    this.submitError = res.message;
                    return;
                }
                this.messageError(res.message);
            });
    }
}
