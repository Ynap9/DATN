import { Injectable, signal } from '@angular/core';
import { IUsageCart, IUsageCartItem } from '@/models/usage-request.model';
import { USAGE_CART_STORAGE_KEY } from '@/shared/constants/usage.constants';

export type UsageCartKind = keyof IUsageCart;

// Giỏ phiếu đang lập của độc giả: phiếu đọc theo hồ sơ, phiếu sao theo văn bản; giữ ở localStorage tới khi gửi phiếu.
// Giữ bằng signal để ô "Thêm vào phiếu" trong bảng tự đổi khi bỏ dòng ở khung giỏ
@Injectable({
    providedIn: 'root',
})
export class UsageCartService {
    readonly cart = signal<IUsageCart>(this.read());

    count() {
        return this.cart().read.length + this.cart().copy.length;
    }

    hasDossier(dossierId: number) {
        return this.cart().read.some((item) => item.dossierId === dossierId);
    }

    hasDocument(documentId: number) {
        return this.cart().copy.some((item) => item.documentId === documentId);
    }

    addDossier(item: IUsageCartItem) {
        if (!this.hasDossier(item.dossierId)) this.save({ ...this.cart(), read: [...this.cart().read, item] });
    }

    addDocument(item: IUsageCartItem) {
        if (item.documentId && !this.hasDocument(item.documentId)) this.save({ ...this.cart(), copy: [...this.cart().copy, item] });
    }

    remove(kind: UsageCartKind, item: IUsageCartItem) {
        this.save({ ...this.cart(), [kind]: this.cart()[kind].filter((row) => row !== item) });
    }

    clear(kind: UsageCartKind) {
        this.save({ ...this.cart(), [kind]: [] });
    }

    private save(cart: IUsageCart) {
        this.cart.set(cart);
        localStorage.setItem(USAGE_CART_STORAGE_KEY, JSON.stringify(cart));
    }

    private read(): IUsageCart {
        try {
            const cart = JSON.parse(localStorage.getItem(USAGE_CART_STORAGE_KEY) ?? '') as IUsageCart;
            return { read: cart.read ?? [], copy: cart.copy ?? [] };
        } catch {
            return { read: [], copy: [] };
        }
    }
}
