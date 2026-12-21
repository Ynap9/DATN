import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { AppInputTextComponent, BaseComponent, SharedImports } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { IDisposalProposalDetail } from '@/models/disposal-proposal.model';
import { DisposalProposalService } from '@/services/disposal-proposal.service';
import { DISPOSAL_PROPOSAL_MAX_LENGTH } from '@/shared/constants/disposal.constants';

// Cơ quan quản lý nhà nước trả đề nghị về cho viên chức sửa, bắt lý do. Đóng trả true khi đã trả lại
@Component({
    selector: 'app-proposal-return-dialog',
    imports: [SharedImports, AppInputTextComponent],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()">
            <div class="mb-3 text-sm text-muted-color">{{ proposal.code }} · ý kiến từng dòng đang nhập không được lưu</div>
            <app-input-text
                label="Lý do"
                formControlName="reason"
                [required]="true"
                [maxlength]="'' + maxLength.TEXT"
                [textarea]="true"
                [rows]="3"
            />
            <div class="mt-6 flex justify-end gap-2">
                <p-button label="Hủy" severity="secondary" [outlined]="true" (onClick)="close()" />
                <p-button type="submit" label="Trả lại" [loading]="saving" />
            </div>
        </form>
    `,
})
export class ProposalReturnDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _proposalService = inject(DisposalProposalService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly proposal: IDisposalProposalDetail = inject(DynamicDialogConfig).data.proposal;
    readonly maxLength = DISPOSAL_PROPOSAL_MAX_LENGTH;
    saving = false;

    override form = new FormGroup({
        reason: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    });

    close() {
        this._ref.close(false);
    }

    onSubmit() {
        this.form.controls.reason.setValue(this.form.controls.reason.value.trim());
        if (this.isFormInvalid()) return;
        this.saving = true;
        this._proposalService
            .return(this.proposal.id, this.form.controls.reason.value)
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã trả lại đề nghị')) this._ref.close(true);
            });
    }
}
