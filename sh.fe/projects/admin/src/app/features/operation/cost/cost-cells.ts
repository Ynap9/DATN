import { Component, inject, input } from '@angular/core';
import { IGetListCostProject, IGetListCostProjectRow, IGetListCostUser } from '@/models/dashboard.model';
import { TBL_CUSTOM_COMP_EMIT } from '@/shared/components/data-table/data-table.component';
import { formatNumber } from '@/shared/utils/number-format';

export const COST_OPEN_PROJECT_ACTION = 'openProject';
export const COST_OPEN_USER_ACTION = 'openUser';

// Ô của dòng tổng: null (không có giá / dự án Hết hạn) hiện "—" như ô số của bảng
export function formatCostCell(value: number | null) {
    return value === null ? '—' : formatNumber(value);
}

// Tiền ở phụ đề dialog kèm "đ"; null hiện "—" không kèm đơn vị
export function formatCostMoney(value: number | null) {
    return value === null ? '—' : `${formatNumber(value)} đ`;
}

// Ô tên dự án: bấm mở dialog chi tiết dự án
@Component({
    selector: 'app-cost-project-name-cell',
    template: `
        <button
            type="button"
            class="cursor-pointer border-0 bg-transparent p-0 text-left font-semibold text-[var(--app-accent)] hover:underline"
            (click)="open()"
        >
            {{ row().name }}
        </button>
    `,
})
export class CostProjectNameCellComponent {
    private readonly _emit = inject(TBL_CUSTOM_COMP_EMIT);

    row = input.required<IGetListCostProject>();
    rowIndex = input<number>();
    data = input<unknown>();

    open() {
        this._emit.emit({ type: COST_OPEN_PROJECT_ACTION, row: this.row() });
    }
}

// Ô người: họ tên (bấm mở dialog chi tiết người), tài khoản ở dòng dưới
@Component({
    selector: 'app-cost-user-cell',
    template: `
        <button type="button" class="block cursor-pointer border-0 bg-transparent p-0 text-left" (click)="open()">
            <span class="block font-semibold text-[var(--app-accent)] hover:underline">{{ row().fullName || row().userName }}</span>
            <span class="block text-xs text-[var(--app-muted)]">{{ row().userName }}</span>
        </button>
    `,
})
export class CostUserCellComponent {
    private readonly _emit = inject(TBL_CUSTOM_COMP_EMIT);

    row = input.required<IGetListCostUser>();
    rowIndex = input<number>();
    data = input<unknown>();

    open() {
        this._emit.emit({ type: COST_OPEN_USER_ACTION, row: this.row() });
    }
}

// Ô người trong chi tiết dự án: nhãn "Đã gỡ" cạnh tên; dòng không có người là văn bản Admin kiểm hộ
@Component({
    selector: 'app-cost-member-cell',
    template: `
        @if (row().userId) {
            <span class="font-semibold">{{ row().fullName || row().userName }}</span>
            @if (row().isRemoved) {
                <span
                    class="ml-1.5 whitespace-nowrap rounded-full bg-[var(--app-bg)] px-2 py-0.5 text-[11px] font-semibold text-[var(--app-muted)]"
                    >Đã gỡ</span
                >
            }
        } @else {
            <span class="italic text-[var(--app-muted)]">Không gắn người</span>
        }
    `,
})
export class CostMemberCellComponent {
    row = input.required<IGetListCostProjectRow>();
    rowIndex = input<number>();
    data = input<unknown>();
}
