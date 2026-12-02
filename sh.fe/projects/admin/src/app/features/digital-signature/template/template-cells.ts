import { Component, inject, input } from '@angular/core';
import { TBL_CUSTOM_COMP_EMIT } from '@/shared/components/data-table/data-table.component';
import { IViewTemplate } from '@/models/template.model';

export type TemplateRow = IViewTemplate & { kindLabel: string; updatedDate: string | null };

export const TEMPLATE_OPEN_ACTION = 'open';

// Ô tên mẫu: bấm vào mở luôn màn cấu hình, mô tả ngắn nằm dưới tên
@Component({
    selector: 'app-template-name-cell',
    template: `
        <button type="button" class="block max-w-full cursor-pointer border-0 bg-transparent p-0 text-left" (click)="open()">
            <span class="block font-semibold text-[var(--app-accent)] hover:underline">{{ row().name }}</span>
            @if (row().description) {
                <span class="block max-w-[28rem] truncate text-[13px] font-normal text-[var(--app-muted)]">{{ row().description }}</span>
            }
        </button>
    `,
})
export class TemplateNameCellComponent {
    private readonly _emit = inject(TBL_CUSTOM_COMP_EMIT);

    row = input.required<TemplateRow>();
    rowIndex = input<number>(0);
    data = input<unknown>();

    open() {
        this._emit.emit({ type: TEMPLATE_OPEN_ACTION, row: this.row() });
    }
}

// Ô các khối chữ ký mẫu có: chữ ký số luôn có, dấu đỏ và chữ ký tay theo ảnh đã tải
@Component({
    selector: 'app-template-blocks-cell',
    template: `
        <span class="flex flex-wrap justify-center gap-1.5">
            <span class="rounded-full bg-[#f1f3f2] px-2.5 py-1 text-xs font-semibold text-[var(--app-muted)]">Chữ ký số</span>
            @if (row().stampImageUrl) {
                <span class="rounded-full bg-[#f1f3f2] px-2.5 py-1 text-xs font-semibold text-[var(--app-muted)]">Dấu đỏ</span>
            }
            @if (row().wetSignatureImageUrl) {
                <span class="rounded-full bg-[#f1f3f2] px-2.5 py-1 text-xs font-semibold text-[var(--app-muted)]">Chữ ký tay</span>
            }
        </span>
    `,
})
export class TemplateBlocksCellComponent {
    row = input.required<TemplateRow>();
    rowIndex = input<number>(0);
    data = input<unknown>();
}
