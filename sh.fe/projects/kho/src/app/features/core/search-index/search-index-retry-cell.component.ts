import { Component, inject, input } from '@angular/core';
import { TBL_CUSTOM_COMP_EMIT } from '@app/ui';
import { ButtonModule } from 'primeng/button';
import { ISearchIndexError } from '@/models/search-index.model';

export const RETRY_ACTION = 'retry';

// Nút đưa hồ sơ lỗi vào lượt cập nhật kế tiếp; đã tới lượt thì khoá
@Component({
    selector: 'app-search-index-retry-cell',
    imports: [ButtonModule],
    template: `
        <p-button label="Thử lại" [text]="true" size="small" [disabled]="!row().lastAttemptDate" [ariaLabel]="'Thử lại ' + row().fileCode" (onClick)="retry()" />
    `,
})
export class SearchIndexRetryCellComponent {
    private readonly _emit = inject(TBL_CUSTOM_COMP_EMIT);

    row = input.required<ISearchIndexError>();
    rowIndex = input<number>(0);
    data = input<unknown>();

    retry() {
        this._emit.emit({ type: RETRY_ACTION, row: this.row() });
    }
}
