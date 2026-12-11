import { Component, input } from '@angular/core';

// Dải vàng báo cặp đang import; màn tự quyết khi nào hiện (theo PairImportStore) và truyền câu phụ của màn
@Component({
    selector: 'app-pair-import-banner',
    template: `
        <div class="flex items-center gap-2.5 rounded-lg border border-[var(--app-amber-line)] bg-[var(--app-amber-soft)] px-3.5 py-2.5 text-[13px] text-[var(--app-amber)]">
            <i class="pi pi-sync text-base"></i>
            <span class="flex-1"><b>Dự án đang cập nhật dữ liệu.</b> {{ note() }}</span>
        </div>
    `,
})
export class PairImportBannerComponent {
    note = input.required<string>();
}
