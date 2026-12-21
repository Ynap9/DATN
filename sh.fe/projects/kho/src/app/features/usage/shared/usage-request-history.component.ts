import { DatePipe } from '@angular/common';
import { Component, input } from '@angular/core';
import { IUsageRequestHistory } from '@/models/usage-request.model';

@Component({
    selector: 'app-usage-request-history',
    imports: [DatePipe],
    template: `
        @for (history of histories(); track $index) {
            <div class="flex gap-3 border-b border-[var(--app-line)] py-2 text-sm">
                <span class="w-36 shrink-0 text-muted-color">{{ history.createdDate | date: 'dd/MM/yyyy HH:mm' }}</span>
                <span class="min-w-0 flex-1 break-words"><b>{{ history.toStatusName }}</b>@if (history.note) { · {{ history.note }} }</span>
                <span class="shrink-0 text-muted-color">{{ history.createdByName }}</span>
            </div>
        } @empty {
            <div class="text-sm text-muted-color">Chưa có</div>
        }
    `,
})
export class UsageRequestHistoryComponent {
    readonly histories = input.required<IUsageRequestHistory[]>();
}
