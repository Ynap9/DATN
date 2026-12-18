import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { AppInputTextComponent, AppSelectComponent, BaseComponent, SharedImports } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { PublishRequestService } from '@/services/publish-request.service';
import {
    MODE_CONDITIONAL,
    MODE_SECRET,
    NATIONALITY_SCOPES,
    ORGANIZATION_SCOPES,
    PUBLISH_LEVEL,
    PUBLISH_LEVELS,
    PUBLISH_MAX_LENGTH,
    SCOPE_ALL,
    scopeToApi,
} from '@/shared/constants/usage.constants';

// Hồ sơ đem đề xuất: mã, chế độ sử dụng và mức hiện tại để khoá mức không hợp lệ
export interface IPublishProposeItem {
    id: number;
    fileCode: string;
    mode: string;
    publishLevel: number;
}

export interface IPublishProposeDialogData {
    dossiers: IPublishProposeItem[];
    // Hạ mức của người duyệt: chỉ cho chọn mức không cao hơn mức thấp nhất đang có, BE tự duyệt nếu khoanh vùng không nới
    lower: boolean;
}

// Hộp Đề xuất công bố / Hạ mức: mức, khoanh vùng hai trục (quốc tịch, cơ quan), lý do bắt buộc. Đóng trả true khi đã gửi để nơi mở tải lại
@Component({
    selector: 'app-publish-propose-dialog',
    imports: [SharedImports, AppSelectComponent, AppInputTextComponent],
    templateUrl: './publish-propose-dialog.component.html',
})
export class PublishProposeDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _publishRequestService = inject(PublishRequestService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly data: IPublishProposeDialogData = this._config.data;
    readonly nationalityScopes = NATIONALITY_SCOPES;
    readonly organizationScopes = ORGANIZATION_SCOPES;
    readonly reasonMaxLength = PUBLISH_MAX_LENGTH.REASON;
    readonly hasConditional = this.data.dossiers.some((dossier) => dossier.mode === MODE_CONDITIONAL);
    readonly hasSecret = this.data.dossiers.some((dossier) => dossier.mode === MODE_SECRET);
    private readonly _lowestLevel = Math.min(...this.data.dossiers.map((dossier) => dossier.publishLevel));
    readonly levels = PUBLISH_LEVELS.map((level) => ({ ...level, disabledReason: this.levelDisabledReason(level.value) }));

    saving = false;

    override form = new FormGroup({
        level: new FormControl<number | null>(this.data.lower ? null : PUBLISH_LEVEL.CATALOG, Validators.required),
        nationalityScope: new FormControl<number>(SCOPE_ALL, { nonNullable: true }),
        organizationScope: new FormControl<number>(SCOPE_ALL, { nonNullable: true }),
        reason: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(PUBLISH_MAX_LENGTH.REASON)] }),
    });

    get isHidden() {
        return this.form.controls.level.value === PUBLISH_LEVEL.HIDDEN;
    }

    override ngOnInit(): void {
        // Mức mặc định bị khoá (vd. có hồ sơ có điều kiện) thì bỏ chọn
        const level = this.levels.find((item) => item.value === this.form.controls.level.value);
        if (level?.disabledReason) this.form.controls.level.setValue(null);
    }

    // Ẩn thì độc giả không thấy nên khoá hai ô khoanh vùng
    selectLevel(level: number) {
        this.form.controls.level.setValue(level);
        const scopes = [this.form.controls.nationalityScope, this.form.controls.organizationScope];
        for (const control of scopes) {
            if (level === PUBLISH_LEVEL.HIDDEN) control.disable();
            else control.enable();
        }
    }

    close() {
        this._ref.close(false);
    }

    onSubmit() {
        // Thẻ chọn mức không phải ô nhập nên không tự hiện lỗi bắt buộc
        if (this.form.controls.level.value === null) {
            this.messageWarning('Chọn mức công bố');
            return;
        }
        if (this.isFormInvalid()) return;
        const value = this.form.getRawValue();
        const reason = value.reason.trim();
        if (!reason) {
            this.messageWarning('Nhập lý do');
            return;
        }
        this.saving = true;
        this._publishRequestService
            .create({
                dossierIds: this.data.dossiers.map((dossier) => dossier.id),
                level: value.level!,
                nationalityScope: this.isHidden ? null : scopeToApi(value.nationalityScope),
                organizationScope: this.isHidden ? null : scopeToApi(value.organizationScope),
                reason,
            })
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                const result = res.data;
                this.messageSuccess(
                    result.autoApproved ? `Đã hạ mức ${result.appliedCount} hồ sơ (${result.code})` : `Đã gửi đề xuất ${result.code}, chờ Lãnh đạo lưu trữ duyệt`,
                );
                this._ref.close(true);
            });
    }

    // Có điều kiện chỉ khai thác qua phiếu nên không lên toàn văn; hạ mức không chọn mức cao hơn mức thấp nhất đang có
    private levelDisabledReason(level: number): string | null {
        if (this.data.lower && level > this._lowestLevel) return 'Cao hơn mức hiện tại';
        if (level === PUBLISH_LEVEL.FULL_TEXT && this.hasConditional) return 'Có hồ sơ sử dụng có điều kiện';
        return null;
    }
}
