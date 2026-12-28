import { Component, inject } from '@angular/core';
import { DynamicDialogConfig } from 'primeng/dynamicdialog';
import { ISearchIndexPage } from '@/models/search-index.model';

// Toàn bộ chữ của một trang đang lưu để lập chỉ mục
@Component({
    selector: 'app-search-index-page-dialog',
    template: `
        <div class="mb-3 text-sm text-muted-color">{{ page.subject || page.docId }}</div>
        <div class="max-h-[60vh] overflow-y-auto rounded-lg border border-[var(--app-line)] bg-[var(--app-bg)] p-4 text-sm leading-relaxed break-words whitespace-pre-wrap">{{
            page.text || 'Trang này không có chữ'
        }}</div>
    `,
})
export class SearchIndexPageDialogComponent {
    readonly page = inject<DynamicDialogConfig<ISearchIndexPage>>(DynamicDialogConfig).data!;
}
