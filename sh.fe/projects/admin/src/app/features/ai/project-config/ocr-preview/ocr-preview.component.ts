import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { SelectModule } from 'primeng/select';
import { debounceTime, distinctUntilChanged, finalize, startWith, Subject, switchMap } from 'rxjs';
import { IAiOcrResult } from '@/models/ai-ocr.model';
import { AiOcrService } from '@/services/ai-ocr.service';
import { SubmissionService } from '@/services/submission.service';
import { BaseComponent } from '@/shared/base/base.component';
import { OCR_PREVIEW_DOCUMENT_SIZE } from '@/shared/constants/project-ai-config.constants';
import { SharedImports } from '@/shared/import.shared';
import { IFieldScopeRow } from '../field-scope-cell.component';
import { formatNumber } from '../format-number';

export interface IOcrPreviewDialogData {
    projectId: number;
    documentTypeId: number;
    fields: IFieldScopeRow[];
}

@Component({
    selector: 'app-ocr-preview',
    imports: [SharedImports, SelectModule],
    templateUrl: './ocr-preview.component.html',
})
export class OcrPreviewComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _data: IOcrPreviewDialogData = inject(DynamicDialogConfig).data;
    private readonly _aiOcrService = inject(AiOcrService);
    private readonly _submissionService = inject(SubmissionService);
    private readonly _destroyRef = inject(DestroyRef);
    private readonly _keyword = new Subject<string>();

    readonly formatNumber = formatNumber;
    documents: { id: number; label: string }[] = [];
    submissionId: number | null = null;
    result: IAiOcrResult | null = null;
    reading = false;

    // Chỉ hiện trường mà lượt đọc có hỏi tới; trường không nằm trong prompt thì không có trong kết quả
    get rows() {
        const result = this.result!;
        return this._data.fields
            .filter((field) => field.key in result.values || result.missing.includes(field.key))
            .map((field) => ({ name: field.name, value: result.values[field.key] }));
    }

    override ngOnInit(): void {
        const { projectId, documentTypeId } = this._data;
        this._keyword
            .pipe(
                debounceTime(300),
                startWith(''),
                distinctUntilChanged(),
                switchMap((keyword) => this._submissionService.paging({ pageNumber: 1, pageSize: OCR_PREVIEW_DOCUMENT_SIZE, projectId, documentTypeId, keyword })),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.documents = res.data.items.map((item) => ({ id: item.id, label: item.fileName || item.name }));
            });
    }

    onFilter(keyword: string) {
        this._keyword.next(keyword?.trim() ?? '');
    }

    read() {
        this.reading = true;
        this.result = null;
        this._aiOcrService
            .preview(this.submissionId!)
            .pipe(
                finalize(() => (this.reading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) this.result = res.data;
            });
    }

    close() {
        this._ref.close();
    }
}
