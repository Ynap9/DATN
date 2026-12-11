import { Component, input } from '@angular/core';
import { formatNumber, IMPORT_VERIFY_NOTE, IVerifyView } from '../data-transfer.constants';

// Bước 4 wizard import: tóm tắt lựa chọn + số chạy thử, khung lỗi import (48.11); chỉ hiển thị, lúc đang import wizard thay bằng khối tiến độ
@Component({
    selector: 'app-import-verify-step',
    templateUrl: './import-verify-step.component.html',
})
export class ImportVerifyStepComponent {
    chips = input.required<string[]>();
    view = input.required<IVerifyView>();
    errorMessage = input<string | null>(null);

    readonly formatNumber = formatNumber;
    readonly note = IMPORT_VERIFY_NOTE;
}
