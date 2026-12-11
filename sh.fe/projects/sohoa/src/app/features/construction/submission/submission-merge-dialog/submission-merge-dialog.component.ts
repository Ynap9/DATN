import { DatePipe } from '@angular/common';
import { Component, effect, input, model, output } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { RadioButtonModule } from 'primeng/radiobutton';
import { IFieldMergeConflict } from '../submission-fields';

export type MergeChoice = 'mine' | 'theirs';

// Hộp chọn từng ô khi lưu bị chặn vì người khác vừa sửa cùng ô; mặc định giữ "Bạn nhập"
@Component({
    selector: 'app-submission-merge-dialog',
    imports: [DatePipe, FormsModule, ButtonModule, DialogModule, RadioButtonModule],
    templateUrl: './submission-merge-dialog.component.html',
})
export class SubmissionMergeDialogComponent {
    conflicts = input.required<IFieldMergeConflict[]>();
    autoMergedNames = input<string[]>([]);
    fileName = input.required<string>();
    modifiedUserName = input<string | null>(null);
    modifiedDate = input<string | null>(null);
    saving = input(false);
    visible = model(false);

    // Giá trị chọn của từng ô xung đột theo Id trường; Huỷ không trả gì vì form đã giữ sẵn bản gộp với lựa chọn mặc định
    save = output<Record<number, string>>();

    choices: Record<number, MergeChoice> = {};

    constructor() {
        effect(() => {
            this.choices = Object.fromEntries(this.conflicts().map((conflict) => [conflict.documentFieldId, 'mine' as MergeChoice]));
        });
    }

    close() {
        this.visible.set(false);
    }

    confirm() {
        this.save.emit(
            Object.fromEntries(
                this.conflicts().map((conflict) => [conflict.documentFieldId, this.choices[conflict.documentFieldId] === 'theirs' ? conflict.theirs : conflict.mine]),
            ),
        );
    }
}
