import { Component, inject, input, output } from '@angular/core';
import { SharedImports } from '@app/ui';
import { PaginatorModule, PaginatorState } from 'primeng/paginator';
import { IFullTextDocument, IFullTextOpenEvent } from '@/models/full-text-search.model';
import { UsageCartService } from '@/services/usage-cart.service';
import { FULL_TEXT_PAGE_SIZE, FULL_TEXT_PAGE_SIZES } from '@/shared/constants/full-text-search.constants';
import { PUBLISH_LEVEL } from '@/shared/constants/usage.constants';

// Kết quả tìm trong nội dung văn bản, dùng chung cho độc giả và cán bộ
@Component({
    selector: 'app-full-text-result',
    imports: [SharedImports, PaginatorModule],
    templateUrl: './full-text-result.component.html',
})
export class FullTextResultComponent {
    readonly cartService = inject(UsageCartService);
    readonly level = PUBLISH_LEVEL;
    readonly pageSizes = FULL_TEXT_PAGE_SIZES;

    readonly items = input.required<IFullTextDocument[]>();
    readonly total = input(0);
    // Từ khoá của lượt tìm đang hiện, trống là chưa tìm
    readonly keyword = input('');
    readonly loading = input(false);
    // Máy chủ tìm kiếm đang tắt
    readonly unavailable = input(false);
    readonly unavailableHint = input('');
    readonly pageNumber = input(1);
    readonly pageSize = input(FULL_TEXT_PAGE_SIZE);
    readonly isReader = input(false);
    readonly canRequest = input(false);

    readonly opened = output<IFullTextOpenEvent>();
    readonly pageChange = output<PaginatorState>();

    documentNumber(item: IFullTextDocument) {
        return [item.codeNumber, item.codeNotation].filter(Boolean).join('/');
    }

    // Phiếu sao theo văn bản
    addToCart(item: IFullTextDocument) {
        const pages = Number(item.numberOfPage);
        this.cartService.addDocument({
            dossierId: item.dossierId,
            fileCode: item.fileCode,
            title: item.dossierTitle,
            documentId: item.documentId,
            docId: item.docId,
            subject: item.subject,
            numberOfPage: Number.isInteger(pages) && pages > 0 ? pages : null,
        });
    }
}
