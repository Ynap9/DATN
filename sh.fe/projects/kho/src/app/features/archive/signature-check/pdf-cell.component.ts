import { Component, inject, input } from '@angular/core';
import { TBL_CUSTOM_COMP_EMIT } from '@app/ui';
import { ButtonModule } from 'primeng/button';
import { TooltipModule } from 'primeng/tooltip';
import { IArchiveSignatureCheckItem } from '@/models/archive-signature-check.model';

export const VIEW_PDF_ACTION = 'viewPdf';

// Nút xem PDF hiện hành của văn bản ngay trên dòng
@Component({
    selector: 'app-pdf-cell',
    imports: [ButtonModule, TooltipModule],
    template: `
        <p-button
            icon="pi pi-file-pdf"
            severity="secondary"
            [text]="true"
            size="small"
            [ariaLabel]="'Xem PDF ' + row().docId"
            pTooltip="Xem PDF"
            tooltipPosition="left"
            (onClick)="open()"
        />
    `,
})
export class PdfCellComponent {
    private readonly _emit = inject(TBL_CUSTOM_COMP_EMIT);

    row = input.required<IArchiveSignatureCheckItem>();
    rowIndex = input<number>(0);
    data = input<unknown>();

    open() {
        this._emit.emit({ type: VIEW_PDF_ACTION, row: this.row() });
    }
}
