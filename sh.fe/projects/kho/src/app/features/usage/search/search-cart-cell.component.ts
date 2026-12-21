import { Component, inject, input } from '@angular/core';
import { SharedImports } from '@app/ui';
import { IViewPublicDossier } from '@/models/archive-search.model';
import { UsageCartService } from '@/services/usage-cart.service';

// Ô "Thêm vào phiếu" của bảng tra cứu: đưa hồ sơ vào giỏ phiếu đọc
@Component({
    selector: 'app-search-cart-cell',
    imports: [SharedImports],
    template: `
        @if (cartService.hasDossier(row().id)) {
            <span class="whitespace-nowrap text-sm text-muted-color"><i class="pi pi-check mr-1"></i>Đã thêm</span>
        } @else {
            <p-button label="Thêm vào phiếu" icon="pi pi-plus" size="small" [text]="true" (onClick)="add()" />
        }
    `,
})
export class SearchCartCellComponent {
    readonly cartService = inject(UsageCartService);
    row = input.required<IViewPublicDossier>();
    rowIndex = input<number>(0);
    data = input<unknown>();

    add() {
        const row = this.row();
        this.cartService.addDossier({ dossierId: row.id, fileCode: row.fileCode, title: row.title });
    }
}
