import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { BaseComponent, IBaseResponse, SharedImports } from '@app/ui';
import { DynamicDialogConfig } from 'primeng/dynamicdialog';
import { finalize, Subscription } from 'rxjs';
import { IUsageCopyDocument } from '@/models/usage-copy.model';
import { UsageCopyService } from '@/services/usage-copy.service';
import { PdfViewerComponent } from '@/shared/components/pdf-viewer/pdf-viewer.component';

export interface IUsageReadingDialogData {
    documents: IUsageCopyDocument[];
}

// Bản đọc theo phiếu (TT05 Đ37): xem trong trang, không tải, không in; mỗi lần mở là một luồng mới từ BE
@Component({
    selector: 'app-usage-reading-dialog',
    imports: [SharedImports, PdfViewerComponent],
    template: `
        <div class="flex h-[75vh] flex-col gap-3 lg:flex-row">
            <div class="flex shrink-0 flex-col overflow-auto rounded-lg border border-[var(--app-line)] lg:w-72">
                @for (document of documents; track document.id) {
                    <button type="button" class="flex w-full cursor-pointer gap-2 border-0 border-b border-[var(--app-line)] px-3 py-2 text-left text-sm"
                        [ngClass]="document.id === selected?.id ? 'bg-[var(--app-accent-soft)]' : 'bg-transparent hover:bg-[var(--app-bg)]'" (click)="select(document)">
                        <span class="w-8 shrink-0 font-semibold text-muted-color">.{{ document.orderNo }}</span>
                        <span class="line-clamp-2 min-w-0 flex-1">{{ document.subject || document.docId }}</span>
                    </button>
                }
            </div>
            <div class="min-h-0 min-w-0 flex-1 overflow-hidden rounded-lg border border-[var(--app-line)]">
                @if (error) {
                    <div class="flex h-full items-center justify-center px-6 text-center text-sm text-muted-color">{{ error }}</div>
                } @else if (reading) {
                    <div class="flex h-full items-center justify-center text-sm text-muted-color"><i class="pi pi-spin pi-spinner mr-2"></i>Đang tạo bản đọc</div>
                } @else {
                    <app-pdf-viewer [src]="pdf" />
                }
            </div>
        </div>
    `,
})
export class UsageReadingDialogComponent extends BaseComponent {
    private readonly _usageCopyService = inject(UsageCopyService);
    private readonly _destroyRef = inject(DestroyRef);
    private _subscription?: Subscription;

    readonly documents = (inject(DynamicDialogConfig).data as IUsageReadingDialogData).documents;
    selected: IUsageCopyDocument | null = null;
    pdf: ArrayBuffer | null = null;
    error: string | null = null;
    reading = false;

    override ngOnInit(): void {
        if (this.documents.length) this.select(this.documents[0]);
    }

    select(document: IUsageCopyDocument) {
        this.selected = document;
        this.pdf = null;
        this.error = null;
        this.reading = true;
        this._subscription?.unsubscribe();
        this._subscription = this._usageCopyService
            .openReadingCopy(document.id)
            .pipe(
                finalize(() => (this.reading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe({
                next: async (response) => {
                    const blob = response.body;
                    if (!blob) return;
                    // Lỗi nghiệp vụ đến dưới dạng JSON ApiResponse trong blob
                    if (!blob.type.includes('pdf')) {
                        const error = await this.errorMessage(blob);
                        if (this.selected === document) this.error = error;
                        return;
                    }
                    const pdf = await blob.arrayBuffer();
                    if (this.selected === document) this.pdf = pdf;
                },
                error: () => (this.error = 'Không tải được bản đọc'),
            });
    }

    private async errorMessage(blob: Blob) {
        try {
            return (JSON.parse(await blob.text()) as IBaseResponse).message || 'Không tải được bản đọc';
        } catch {
            return 'Không tải được bản đọc';
        }
    }
}
