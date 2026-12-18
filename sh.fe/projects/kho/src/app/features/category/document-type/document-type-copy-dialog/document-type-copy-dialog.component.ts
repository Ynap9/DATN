import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { AppSelectComponent, BaseComponent, SharedImports } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { DocumentTypeService } from '@/services/document-type.service';

// Đủ chứa cả 32 loại trong một trang
const ALL_TYPES_PAGE_SIZE = 100;

// Chép cấu hình trường từ một loại khác sang loại đang xem: ghi đè tên, thứ tự, cờ của trường TT05, thêm trường nội bộ còn thiếu, không xoá gì
@Component({
    selector: 'app-document-type-copy-dialog',
    imports: [SharedImports, AppSelectComponent],
    templateUrl: './document-type-copy-dialog.component.html',
})
export class DocumentTypeCopyDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _documentTypeService = inject(DocumentTypeService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly documentTypeId: number = this._config.data.documentTypeId;
    readonly documentTypeLabel: string = this._config.data.documentTypeLabel;

    sourceOptions: { label: string; value: number }[] = [];
    submitting = false;

    override form = new FormGroup({
        sourceId: new FormControl<number | null>(null, Validators.required),
    });

    override ngOnInit(): void {
        this.loading = true;
        this._documentTypeService
            .findPaging({ pageNumber: this.START_PAGE_NUMBER, pageSize: ALL_TYPES_PAGE_SIZE })
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) {
                    this.sourceOptions = res.data.items
                        .filter((item) => item.id !== this.documentTypeId)
                        .map((item) => ({ label: `${item.code} · ${item.name}`, value: item.id }));
                }
            });
    }

    close() {
        this._ref.close(false);
    }

    onSubmit() {
        if (this.isFormInvalid()) return;

        this.submitting = true;
        this._documentTypeService
            .copyFrom(this.documentTypeId, this.form.getRawValue().sourceId!)
            .pipe(
                finalize(() => (this.submitting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã chép cấu hình trường')) {
                    this._ref.close(true);
                }
            });
    }
}
