import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { AppInputTextComponent, BaseComponent, SharedImports } from '@app/ui';
import { CheckboxModule } from 'primeng/checkbox';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { IDisposalListItem } from '@/models/disposal-list.model';
import { DisposalProposalService } from '@/services/disposal-proposal.service';
import { DISPOSAL_PROPOSAL_MAX_LENGTH } from '@/shared/constants/disposal.constants';

// Lập đề nghị hủy Nháp từ các dòng đã chọn của một năm danh mục; dòng có cảnh báo phải tích "Đã xem cảnh báo" từng dòng.
// Đóng trả id đề nghị vừa lập
@Component({
    selector: 'app-proposal-create-dialog',
    imports: [SharedImports, AppInputTextComponent, CheckboxModule],
    template: `
        <div class="flex flex-col gap-4">
            <div class="text-sm text-muted-color">
                Danh mục năm {{ listYear }} · {{ items.length }} dòng · lưu ở trạng thái Nháp, chưa gửi thẩm định
            </div>
            @if (warningItems.length) {
                <div>
                    <div class="mb-2 text-sm font-semibold">{{ warningItems.length }} dòng có cảnh báo, xem và tích từng dòng</div>
                    <div class="max-h-[45vh] overflow-auto rounded-xl border border-[var(--app-line)]">
                        @for (item of warningItems; track item.id) {
                            <div class="border-b border-[var(--app-line)] px-4 py-3 text-sm last:border-b-0">
                                <div class="font-semibold">{{ item.code }}</div>
                                <div class="text-muted-color">{{ item.title }}</div>
                                @for (warning of item.warnings; track warning.type) {
                                    <div class="mt-1 flex items-start gap-2 text-[var(--app-amber)]">
                                        <i class="pi pi-exclamation-triangle mt-0.5"></i>{{ warning.text }}
                                    </div>
                                }
                                <label class="mt-2 inline-flex cursor-pointer items-center gap-2">
                                    <p-checkbox [binary]="true" [ngModel]="acknowledged.has(item.id)" (ngModelChange)="toggle(item.id)" />Đã
                                    xem cảnh báo
                                </label>
                            </div>
                        }
                    </div>
                </div>
            }
            <app-input-text label="Ghi chú" [formControl]="note" [maxlength]="'' + maxLength.TEXT" [textarea]="true" [rows]="2" />
            <div class="flex items-center justify-end gap-2">
                @if (remaining) {
                    <span class="mr-auto text-sm text-muted-color">Còn {{ remaining }} dòng chưa tích</span>
                }
                <p-button label="Hủy" severity="secondary" [outlined]="true" (onClick)="close()" />
                <p-button label="Lập đề nghị" [disabled]="remaining > 0" [loading]="saving" (onClick)="submit()" />
            </div>
        </div>
    `,
})
export class ProposalCreateDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _proposalService = inject(DisposalProposalService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly listYear: number = this._config.data.listYear;
    readonly items: IDisposalListItem[] = this._config.data.items;
    readonly warningItems = this.items.filter((item) => item.warnings.length);
    readonly maxLength = DISPOSAL_PROPOSAL_MAX_LENGTH;
    readonly acknowledged = new Set<number>();
    note = new FormControl('', { nonNullable: true });
    saving = false;

    get remaining() {
        return this.warningItems.length - this.acknowledged.size;
    }

    toggle(id: number) {
        if (!this.acknowledged.delete(id)) this.acknowledged.add(id);
    }

    close() {
        this._ref.close();
    }

    submit() {
        this.saving = true;
        this._proposalService
            .create({
                listYear: this.listYear,
                note: this.note.value.trim(),
                items: this.items.map((item) => ({ listItemId: item.id, warningAcknowledged: this.acknowledged.has(item.id) })),
            })
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã lập đề nghị hủy')) this._ref.close(res.data.id);
            });
    }
}
