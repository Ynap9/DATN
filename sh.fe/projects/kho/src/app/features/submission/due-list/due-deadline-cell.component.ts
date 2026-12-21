import { Component, input } from '@angular/core';
import { DatePipe } from '@angular/common';
import { IViewSubmissionDue } from '@/models/submission-due.model';
import { SUBMISSION_DUE_STATUS } from '@/shared/constants/submission.constants';

// Ô Hạn nộp: đỏ khi quá hạn, vàng khi sắp đến hạn
@Component({
    selector: 'app-due-deadline-cell',
    imports: [DatePipe],
    template: `<span class="whitespace-nowrap" [style.color]="color" [class.font-semibold]="!!color">{{ row().deadline | date: 'dd/MM/yyyy' }}</span>`,
})
export class DueDeadlineCellComponent {
    row = input.required<IViewSubmissionDue>();
    rowIndex = input<number>(0);
    data = input<unknown>();

    get color() {
        if (this.row().status === SUBMISSION_DUE_STATUS.OVERDUE) return 'var(--app-red)';
        return this.row().status === SUBMISSION_DUE_STATUS.DUE_SOON ? 'var(--app-amber)' : null;
    }
}
