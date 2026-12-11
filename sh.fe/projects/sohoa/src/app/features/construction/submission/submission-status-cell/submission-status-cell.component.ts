import { Component, computed, input } from '@angular/core';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';
import { ENTRY_RETURN_LIMIT, SUBMISSION_CHECK_STATUSES, SUBMISSION_QA_STATUS, SUBMISSION_QA_STATUSES } from '@/shared/constants/submission.constants';

type StatusRow = { statusCheck: number; statusQa: number; qaReason: string | null };

const TEMPLATE = `<p-tag [value]="status()?.label ?? '—'" [severity]="status()?.severity" [rounded]="true" [pTooltip]="tooltip()" tooltipPosition="top" />`;

// Ô tag trạng thái Kiểm của bảng văn bản (DataTable CUSTOM_COMP luôn truyền đủ { row, rowIndex, data })
@Component({
    selector: 'app-submission-check-status-cell',
    imports: [TagModule, TooltipModule],
    template: TEMPLATE,
})
export class SubmissionCheckStatusCellComponent {
    row = input.required<StatusRow>();
    rowIndex = input<number>();
    data = input<unknown>();

    status = computed(() => SUBMISSION_CHECK_STATUSES.find((item) => item.value === this.row().statusCheck));
    tooltip = computed(() => '');
}

// Ô tag trạng thái QA; Không đạt thì tooltip lý do QA
@Component({
    selector: 'app-submission-qa-status-cell',
    imports: [TagModule, TooltipModule],
    template: TEMPLATE,
})
export class SubmissionQaStatusCellComponent {
    row = input.required<StatusRow>();
    rowIndex = input<number>();
    data = input<unknown>();

    status = computed(() => SUBMISSION_QA_STATUSES.find((item) => item.value === this.row().statusQa));
    tooltip = computed(() => (this.row().statusQa === SUBMISSION_QA_STATUS.FAILED ? this.row().qaReason ?? '' : ''));
}

// Ô "Lần trả" của người nhập: "n / 3", còn 1 lần trước khi về pool thì cam; chưa bị trả thì trống
@Component({
    selector: 'app-submission-return-count-cell',
    imports: [TagModule],
    template: `@if (row().returnCount) {
        <p-tag
            [value]="row().returnCount + ' / ' + limit"
            [severity]="row().returnCount === limit - 1 ? 'warn' : 'secondary'"
            [rounded]="true"
        />
    }`,
})
export class SubmissionReturnCountCellComponent {
    row = input.required<{ returnCount: number | null }>();
    rowIndex = input<number>();
    data = input<unknown>();

    readonly limit = ENTRY_RETURN_LIMIT;
}

// Ô "Ký số": có bản ký thì tag "Đã ký", chưa thì trống
@Component({
    selector: 'app-submission-signed-cell',
    imports: [TagModule],
    template: `@if (row().signedDate) {
        <p-tag value="Đã ký" severity="success" [rounded]="true" />
    }`,
})
export class SubmissionSignedCellComponent {
    row = input.required<{ signedDate: string | null }>();
    rowIndex = input<number>();
    data = input<unknown>();
}

// Ô "Người giữ" của quản lý: tên người nhập đang giữ; không ai giữ mà đang bị trả thì tag "Về pool"
@Component({
    selector: 'app-submission-holder-cell',
    imports: [TagModule],
    template: `@if (row().holderUserName) {
        {{ row().holderUserName }}
    } @else if (row().isInPool) {
        <p-tag value="Về pool" severity="warn" [rounded]="true" />
    } @else {
        —
    }`,
})
export class SubmissionHolderCellComponent {
    row = input.required<{ holderUserName: string | null; isInPool: boolean }>();
    rowIndex = input<number>();
    data = input<unknown>();
}
