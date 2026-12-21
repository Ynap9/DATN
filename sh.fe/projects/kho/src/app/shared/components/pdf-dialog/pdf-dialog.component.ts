import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { BaseComponent, IBaseResponseWithData, SharedImports } from '@app/ui';
import { DialogService, DynamicDialogConfig } from 'primeng/dynamicdialog';
import { Observable } from 'rxjs';
import { PdfViewerComponent } from '@/shared/components/pdf-viewer/pdf-viewer.component';

// Mở hộp xem PDF; fileUrl$ lấy link tạm mới mỗi lần mở
export function openPdfDialog(dialogService: DialogService, header: string, fileUrl$: Observable<IBaseResponseWithData<{ url: string }>>) {
    return dialogService.open(PdfDialogComponent, {
        header,
        width: '900px',
        breakpoints: { '960px': '95vw' },
        modal: true,
        closable: true,
        data: { fileUrl$ },
    });
}

// Hộp xem một tệp PDF của kho
@Component({
    selector: 'app-pdf-dialog',
    imports: [SharedImports, PdfViewerComponent],
    template: `
        <div class="h-[70vh]">
            @if (error) {
                <div class="flex h-full items-center justify-center text-[var(--app-red)]">{{ error }}</div>
            } @else if (url) {
                <app-pdf-viewer [src]="url" />
            } @else {
                <div class="flex h-full items-center justify-center text-muted-color"><i class="pi pi-spin pi-spinner"></i></div>
            }
        </div>
    `,
})
export class PdfDialogComponent extends BaseComponent {
    private readonly _fileUrl$: Observable<IBaseResponseWithData<{ url: string }>> = inject(DynamicDialogConfig).data.fileUrl$;
    private readonly _destroyRef = inject(DestroyRef);

    url: string | null = null;
    error: string | null = null;

    override ngOnInit(): void {
        this._fileUrl$.pipe(takeUntilDestroyed(this._destroyRef)).subscribe({
            next: (res) => {
                if (this.isResponseSucceed(res, false)) this.url = res.data.url;
                else this.error = res.message || 'Không mở được tệp';
            },
            error: () => (this.error = 'Không mở được tệp'),
        });
    }
}
