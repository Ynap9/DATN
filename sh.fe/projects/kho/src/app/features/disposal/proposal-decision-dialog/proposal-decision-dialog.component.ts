import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { AppCalendarComponent, AppInputTextComponent, BaseComponent, SharedImports } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { IDisposalProposalDetail } from '@/models/disposal-proposal.model';
import { DisposalProposalService } from '@/services/disposal-proposal.service';
import { DISPOSAL_PROPOSAL_MAX_LENGTH } from '@/shared/constants/disposal.constants';
import { formatFileSize } from '@/shared/utils/file-size';

// Căn cứ quyết định hủy ban hành ngoài hệ thống (TT05 Đ50.3): số, ngày, người ký, tệp PDF. Đóng trả true khi đã lưu
@Component({
    selector: 'app-proposal-decision-dialog',
    imports: [SharedImports, AppCalendarComponent, AppInputTextComponent],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()">
            <div class="mb-4 text-sm text-muted-color">{{ proposal.code }} · {{ proposal.agreedCount }} dòng được đồng ý</div>
            <div class="flex flex-col gap-4">
                <app-input-text
                    label="Số quyết định"
                    formControlName="decisionNo"
                    [required]="true"
                    [maxlength]="'' + maxLength.DECISION_NO"
                />
                <app-calendar
                    label="Ngày quyết định"
                    formControlName="decisionDate"
                    valueFormat="YYYY-MM-DD"
                    [maxDate]="today"
                    [required]="true"
                />
                <app-input-text
                    label="Người ký"
                    formControlName="decisionSigner"
                    [required]="true"
                    [maxlength]="'' + maxLength.DECISION_SIGNER"
                />
                <div class="flex flex-wrap items-center gap-3">
                    <p-button
                        icon="pi pi-upload"
                        label="Tệp quyết định (PDF)"
                        severity="secondary"
                        [outlined]="true"
                        (onClick)="fileInput.click()"
                    />
                    <input #fileInput type="file" class="hidden" accept=".pdf,application/pdf" (change)="onFileSelected($event)" />
                    @if (file) {
                        <span class="min-w-0 text-sm break-all">{{ file.name }} · {{ formatFileSize(file.size) }}</span>
                    } @else {
                        <span class="text-sm" [class]="fileMissing ? 'text-[var(--app-red)]' : 'text-muted-color'">Chưa chọn tệp</span>
                    }
                </div>
            </div>
            <div class="mt-6 flex justify-end gap-2">
                <p-button label="Hủy" severity="secondary" [outlined]="true" (onClick)="close()" />
                <p-button type="submit" label="Lưu quyết định" [loading]="saving" />
            </div>
        </form>
    `,
})
export class ProposalDecisionDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _proposalService = inject(DisposalProposalService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly proposal: IDisposalProposalDetail = inject(DynamicDialogConfig).data.proposal;
    readonly maxLength = DISPOSAL_PROPOSAL_MAX_LENGTH;
    readonly formatFileSize = formatFileSize;
    readonly today = new Date();
    file: File | null = null;
    fileMissing = false;
    saving = false;

    override form = new FormGroup({
        decisionNo: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
        decisionDate: new FormControl<string | null>(null, Validators.required),
        decisionSigner: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    });

    onFileSelected(event: Event) {
        const input = event.target as HTMLInputElement;
        this.file = input.files?.[0] ?? this.file;
        this.fileMissing = !this.file;
        input.value = '';
    }

    close() {
        this._ref.close(false);
    }

    onSubmit() {
        const { decisionNo, decisionSigner } = this.form.controls;
        decisionNo.setValue(decisionNo.value.trim());
        decisionSigner.setValue(decisionSigner.value.trim());
        this.fileMissing = !this.file;
        if (this.isFormInvalid() || !this.file) return;
        const value = this.form.getRawValue();
        this.saving = true;
        this._proposalService
            .decide(this.proposal.id, {
                decisionNo: value.decisionNo,
                decisionDate: value.decisionDate!,
                decisionSigner: value.decisionSigner,
                file: this.file,
            })
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã lưu quyết định')) this._ref.close(true);
            });
    }
}
