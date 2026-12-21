import { Component, input } from '@angular/core';

// Người gửi và cơ quan công tác hai dòng
@Component({
    selector: 'app-tracking-sender-cell',
    template: `
        <div>{{ row().senderName }}</div>
        @if (row().organization) {
            <div class="text-xs text-muted-color">{{ row().organization }}</div>
        }
    `,
})
export class TrackingSenderCellComponent {
    row = input.required<{ senderName: string | null; organization: string | null }>();
    rowIndex = input<number>(0);
    data = input<unknown>();
}
