import { Component, computed, inject, input } from '@angular/core';
import { StatusBadge, TBL_CUSTOM_COMP_EMIT } from '@app/ui';
import { IDisposalListItem } from '@/models/disposal-list.model';
import { disposalStatusBadge } from '@/shared/constants/disposal.constants';

export const OPEN_PROPOSAL_ACTION = 'openProposal';

// Trạng thái dòng danh mục; dòng đang nằm trong đề nghị hủy chưa xong thì hiện mã đề nghị, bấm mở đề nghị
@Component({
    selector: 'app-disposal-status-cell',
    imports: [StatusBadge],
    template: `
        @if (row().proposalId) {
            <button type="button" class="cursor-pointer border-0 bg-transparent p-0" (click)="open()">
                <app-status-badge [badge]="{ label: 'Trong đề nghị ' + row().proposalCode, tone: 'blue' }" />
            </button>
        } @else {
            <app-status-badge [badge]="badge()" />
        }
    `,
})
export class DisposalStatusCellComponent {
    private readonly _emit = inject(TBL_CUSTOM_COMP_EMIT);

    row = input.required<IDisposalListItem>();
    rowIndex = input<number>(0);
    data = input<unknown>();

    readonly badge = computed(() => disposalStatusBadge(this.row()));

    open() {
        this._emit.emit({ type: OPEN_PROPOSAL_ACTION, row: this.row() });
    }
}
