import { Component, inject } from '@angular/core';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { IViewRunProjectAiOcr } from '@/models/ai-ocr.model';
import { AI_OCR_EDITED_MODE } from '@/shared/constants/project-ai-config.constants';
import { SharedImports } from '@/shared/import.shared';
import { formatNumber } from '../format-number';

// Hỏi cách xử lý văn bản đã sửa trước khi OCR cả dự án; đóng với EDITED_MODE đã chọn, Huỷ thì đóng rỗng
@Component({
    selector: 'app-ocr-run-confirm',
    imports: [SharedImports],
    templateUrl: './ocr-run-confirm.component.html',
})
export class OcrRunConfirmComponent {
    private readonly _ref = inject(DynamicDialogRef);
    readonly summary: IViewRunProjectAiOcr = inject(DynamicDialogConfig).data;
    readonly mode = AI_OCR_EDITED_MODE;
    readonly formatNumber = formatNumber;

    choose(mode?: string) {
        this._ref.close(mode);
    }
}
