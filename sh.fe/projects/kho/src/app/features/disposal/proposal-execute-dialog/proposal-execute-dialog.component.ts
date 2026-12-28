import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { BaseComponent, SharedImports } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { IDisposalProposalDetail } from '@/models/disposal-proposal.model';
import { DisposalProposalService } from '@/services/disposal-proposal.service';

// Xác nhận lệnh hủy (NĐ 113 Đ20.3): gõ lại đúng mã đề nghị mới bấm được, hủy xong không khôi phục được. Đóng trả true khi đã bắt đầu
@Component({
    selector: 'app-proposal-execute-dialog',
    imports: [SharedImports],
    template: `
        <div class="mb-4 text-sm text-muted-color">{{ proposal.code }} · {{ count }} dòng · không khôi phục được</div>
        <div class="mb-4 rounded-xl border border-[var(--app-red-line)] bg-[var(--app-red-soft)] px-4 py-3 text-sm">
            <div class="mb-1 font-semibold">Xoá vĩnh viễn</div>
            Tệp văn bản và mọi phiên bản, gói AIP, các bản trong bộ sao lưu thứ hai. Tệp sao lưu CSDL còn đặc tả và chữ tách từ tài liệu, không sửa được, ghi
            rõ ở kết quả thực hiện.
        </div>
        <label class="mb-1 block text-sm font-medium" for="execute-confirm-code">
            Gõ lại mã đề nghị để xác nhận <span class="text-[var(--app-red)]">*</span>
        </label>
        <input
            pInputText
            id="execute-confirm-code"
            class="w-full"
            autocomplete="off"
            [placeholder]="proposal.code"
            [formControl]="confirmCode"
        />
        <div class="mt-6 flex justify-end gap-2">
            <p-button label="Hủy" severity="secondary" [outlined]="true" (onClick)="close()" />
            <p-button
                icon="pi pi-trash"
                label="Thực hiện hủy"
                severity="danger"
                [disabled]="confirmCode.value.trim() !== proposal.code"
                [loading]="saving"
                (onClick)="submit()"
            />
        </div>
    `,
})
export class ProposalExecuteDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _proposalService = inject(DisposalProposalService);
    private readonly _destroyRef = inject(DestroyRef);
    private readonly _requestId = crypto.randomUUID();

    readonly proposal: IDisposalProposalDetail = inject(DynamicDialogConfig).data.proposal;
    // Chạy lại sau lỗi chỉ hủy các dòng chưa hủy
    readonly count = this.proposal.agreedCount - this.proposal.destroyedCount;
    confirmCode = new FormControl('', { nonNullable: true });
    saving = false;

    close() {
        this._ref.close(false);
    }

    submit() {
        this.saving = true;
        this._proposalService
            .execute(this.proposal.id, this.confirmCode.value.trim(), this._requestId)
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã bắt đầu thực hiện hủy')) this._ref.close(true);
            });
    }
}
