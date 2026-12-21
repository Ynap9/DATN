import { DatePipe } from '@angular/common';
import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { StatusBadge } from '@app/ui';
import { TooltipModule } from 'primeng/tooltip';
import { IArchiveSignatureCheckItem } from '@/models/archive-signature-check.model';
import { ARCHIVE_SIGNATURE_STATUS, ARCHIVE_SIGNATURE_STATUSES } from '@/shared/constants/archive-signature-check.constants';
import { findBadge } from '@/shared/constants/archive.constants';
import { SIGNING_BATCH_ID_PARAM, SIGNING_BATCH_URL } from '@/shared/constants/digital-signature.constants';

// Ô trạng thái chữ ký: rê chuột thấy lý do; dòng dưới ghi việc đã xảy ra sau lượt kiểm (đang ở lô ký, đã gia hạn). Chỉ chủ lô mở được lô
@Component({
    selector: 'app-signature-status-cell',
    imports: [DatePipe, RouterLink, StatusBadge, TooltipModule],
    template: `
        <span [pTooltip]="row().message ?? ''" tooltipPosition="top"><app-status-badge [badge]="badge()" /></span>
        @if (row().openBatch; as batch) {
            <div class="mt-1 text-xs text-muted-color">
                @if (batch.isOwner) {
                    <a
                        class="text-[var(--app-accent)] hover:underline"
                        [routerLink]="signingUrl"
                        [queryParams]="batchParams(batch.signingBatchId)"
                    >
                        Đang ở lô ký #{{ batch.signingBatchId }}
                    </a>
                } @else {
                    Đang ở lô ký #{{ batch.signingBatchId }} của {{ batch.createdByName }}
                }
            </div>
        } @else if (row().signedDate) {
            <div class="mt-1 text-xs text-muted-color">{{ signedLabel() }} {{ row().signedDate | date: 'dd/MM/yyyy' }}</div>
        }
    `,
})
export class SignatureStatusCellComponent {
    readonly signingUrl = SIGNING_BATCH_URL;

    row = input.required<IArchiveSignatureCheckItem>();
    rowIndex = input<number>(0);
    data = input<unknown>();

    readonly badge = computed(() => findBadge(ARCHIVE_SIGNATURE_STATUSES, this.row().status));
    readonly signedLabel = computed(() => (this.row().status === ARCHIVE_SIGNATURE_STATUS.NO_SIGNATURE ? 'Đã ký' : 'Đã gia hạn'));

    batchParams(batchId: number) {
        return { [SIGNING_BATCH_ID_PARAM]: batchId };
    }
}
