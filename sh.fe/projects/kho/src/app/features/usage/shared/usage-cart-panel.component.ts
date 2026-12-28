import { Component, inject, model } from '@angular/core';
import { Router } from '@angular/router';
import { SharedImports } from '@app/ui';
import { DrawerModule } from 'primeng/drawer';
import { SelectButtonModule } from 'primeng/selectbutton';
import { IUsageCartItem } from '@/models/usage-request.model';
import { UsageCartKind, UsageCartService } from '@/services/usage-cart.service';
import { REQUEST_KIND, USAGE_MY_REQUEST_NEW_PATH, USAGE_MY_REQUEST_URL } from '@/shared/constants/usage.constants';

// Phiếu đang lập: phiếu Đọc theo hồ sơ, phiếu Sao theo văn bản; Lập phiếu mở form với các dòng trong giỏ
@Component({
    selector: 'app-usage-cart-panel',
    imports: [SharedImports, DrawerModule, SelectButtonModule],
    template: `
        <p-drawer header="Phiếu đang lập" position="right" [(visible)]="visible" styleClass="w-full sm:w-[28rem]">
            <p-selectbutton class="mb-4" [(ngModel)]="kind" [options]="kinds" optionLabel="label" optionValue="value" [allowEmpty]="false" />
            @for (item of items; track $index) {
                <div class="flex items-start gap-2 border-b border-[var(--app-line)] py-2 text-sm">
                    <div class="min-w-0 flex-1">
                        <div class="font-semibold">{{ item.docId ?? item.fileCode }}</div>
                        <div class="line-clamp-2 text-muted-color">{{ item.subject || item.title }}</div>
                    </div>
                    <p-button icon="pi pi-times" severity="secondary" [text]="true" [rounded]="true" pTooltip="Bỏ khỏi phiếu" (onClick)="remove(item)" />
                </div>
            } @empty {
                <div class="py-6 text-center text-sm text-muted-color">
                    {{ kind === 'read' ? 'Bấm "Thêm vào phiếu" ở hồ sơ cần đọc' : 'Bấm "Xin bản sao" ở văn bản trong mục lục hồ sơ' }}
                </div>
            }
            <ng-template #footer>
                <div class="flex items-center gap-2">
                    <span class="mr-auto text-sm text-muted-color">{{ dossierCount }} hồ sơ</span>
                    <p-button label="Lập phiếu" icon="pi pi-file-edit" [disabled]="!items.length" (onClick)="create()" />
                </div>
            </ng-template>
        </p-drawer>
    `,
})
export class UsageCartPanelComponent {
    private readonly _cartService = inject(UsageCartService);
    private readonly _router = inject(Router);

    readonly visible = model(false);
    readonly kinds = [
        { value: 'read', label: 'Đọc' },
        { value: 'copy', label: 'Sao chép' },
    ];
    kind: UsageCartKind = 'read';

    get items() {
        return this._cartService.cart()[this.kind];
    }

    // Phiếu sao đếm số hồ sơ chứa các văn bản (TT06 Đ22.1)
    get dossierCount() {
        return new Set(this.items.map((item) => item.dossierId)).size;
    }

    remove(item: IUsageCartItem) {
        this._cartService.remove(this.kind, item);
    }

    create() {
        this.visible.set(false);
        this._router.navigate([USAGE_MY_REQUEST_URL, USAGE_MY_REQUEST_NEW_PATH], {
            queryParams: { kind: this.kind === 'read' ? REQUEST_KIND.READ : REQUEST_KIND.COPY },
        });
    }
}
