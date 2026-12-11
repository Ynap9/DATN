import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { InputNumberModule } from 'primeng/inputnumber';
import { SkeletonModule } from 'primeng/skeleton';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { finalize } from 'rxjs';
import { QaAssignmentService } from '@/services/qa-assignment.service';
import { BaseComponent } from '@/shared/base/base.component';
import {
    calcFailThreshold,
    calcSampleSize,
    QA_SAMPLING_DEFAULT,
    QA_SAMPLING_PERCENT_MAX,
    QA_SAMPLING_PERCENT_MIN,
} from '@/shared/constants/qa-assignment.constants';
import { SharedImports } from '@/shared/import.shared';

export interface IQaSamplingConfigDialogData {
    projectId: number;
    projectName: string;
}

// Số văn bản của phiếu dùng cho câu ví dụ
const EXAMPLE_DOCUMENT_COUNT = 100;
const PERCENT_VALIDATORS = [Validators.required, Validators.min(QA_SAMPLING_PERCENT_MIN), Validators.max(QA_SAMPLING_PERCENT_MAX)];

// Bật / tắt chấm mẫu và cỡ mẫu, ngưỡng trượt của dự án; đóng với true khi đã lưu
@Component({
    selector: 'app-qa-sampling-config-dialog',
    imports: [SharedImports, InputNumberModule, SkeletonModule, ToggleSwitchModule],
    templateUrl: './qa-sampling-config-dialog.component.html',
})
export class QaSamplingConfigDialogComponent extends BaseComponent implements OnInit {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _data: IQaSamplingConfigDialogData = inject(DynamicDialogConfig).data;
    private readonly _qaAssignmentService = inject(QaAssignmentService);
    private readonly _destroyRef = inject(DestroyRef);
    // Trạng thái bật đã lưu: lưu lỗi (357 / 360…) thì công tắc quay về giá trị này
    private _savedEnabled = false;

    readonly projectName = this._data.projectName;
    readonly percentMin = QA_SAMPLING_PERCENT_MIN;
    readonly percentMax = QA_SAMPLING_PERCENT_MAX;

    override form = new FormGroup({
        isEnabled: new FormControl(false, { nonNullable: true }),
        samplePercent: new FormControl<number | null>(QA_SAMPLING_DEFAULT.SAMPLE_PERCENT, PERCENT_VALIDATORS),
        thresholdPercent: new FormControl<number | null>(QA_SAMPLING_DEFAULT.THRESHOLD_PERCENT, PERCENT_VALIDATORS),
    });
    loaded = false;
    saving = false;

    // "Phiếu 100 văn bản → bốc 30 mẫu; sai từ 15 mẫu là trượt."; null khi số chưa hợp lệ
    get example(): string | null {
        const { samplePercent, thresholdPercent } = this.form.getRawValue();
        if (this.form.controls.samplePercent.invalid || this.form.controls.thresholdPercent.invalid) return null;
        const sampleSize = calcSampleSize(EXAMPLE_DOCUMENT_COUNT, samplePercent!);
        const failThreshold = calcFailThreshold(sampleSize, thresholdPercent!);
        return `Phiếu ${EXAMPLE_DOCUMENT_COUNT} văn bản → bốc ${sampleSize} mẫu; sai từ ${failThreshold} mẫu là trượt.`;
    }

    override ngOnInit(): void {
        this._qaAssignmentService
            .findConfig(this._data.projectId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) {
                    this.close();
                    return;
                }
                this._savedEnabled = res.data.isEnabled;
                this.form.setValue({
                    isEnabled: res.data.isEnabled,
                    samplePercent: res.data.samplePercent,
                    thresholdPercent: res.data.thresholdPercent,
                });
                this.loaded = true;
            });
    }

    onSubmit() {
        if (this.form.invalid || this.saving) return;
        const { isEnabled, samplePercent, thresholdPercent } = this.form.getRawValue();
        this.saving = true;
        this._qaAssignmentService
            .updateConfig({ projectId: this._data.projectId, isEnabled, samplePercent: samplePercent!, thresholdPercent: thresholdPercent! })
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã lưu cấu hình chấm mẫu')) {
                    this._ref.close(true);
                    return;
                }
                this.form.controls.isEnabled.setValue(this._savedEnabled);
            });
    }

    close() {
        this._ref.close();
    }
}
