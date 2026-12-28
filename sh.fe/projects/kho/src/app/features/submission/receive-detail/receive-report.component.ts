import { HttpResponse } from '@angular/common/http';
import { Component, DestroyRef, EventEmitter, inject, Input, OnChanges, Output, SimpleChanges } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { AppInputTextComponent, BaseComponent, SharedImports, Utils } from '@app/ui';
import { DialogModule } from 'primeng/dialog';
import { finalize, Observable } from 'rxjs';
import { IProcessReport, ISaveProcessReport } from '@/models/submission-receive.model';
import { SubmissionReceiveService } from '@/services/submission-receive.service';
import { RECEIVE_MAX_LENGTH } from '@/shared/constants/submission.constants';
import { readErrorResponse } from '@/shared/utils/file-response';

// Hộp Báo cáo kết quả xử lý nghiệp vụ (TT05 Đ24.4, mẫu BC_XULY): số đạt / không đạt tự tính chỉ đọc, viên chức nhập số ký hiệu, địa danh
// và đề xuất; Tải DOCX dựng lại từ mẫu hiện hành theo phần đã lưu. Đã trình thì chỉ đọc
@Component({
    selector: 'app-receive-report',
    imports: [SharedImports, DialogModule, AppInputTextComponent],
    templateUrl: './receive-report.component.html',
})
export class ReceiveReportComponent extends BaseComponent implements OnChanges {
    private readonly _receiveService = inject(SubmissionReceiveService);
    private readonly _destroyRef = inject(DestroyRef);

    @Input({ required: true }) registrationId!: number;
    @Input() editable = false;
    @Input() visible = false;
    @Output() visibleChange = new EventEmitter<boolean>();

    readonly maxLength = RECEIVE_MAX_LENGTH;
    data: IProcessReport | null = null;
    saving = false;

    override form = new FormGroup({
        symbolNo: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
        placeName: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
        agencyProposal: new FormControl('', { nonNullable: true }),
        approverProposal: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    });

    // Không nạp ở (onShow) của p-dialog: PrimeNG phát sự kiện đó ngoài zone, dữ liệu về mà hộp không vẽ lại
    ngOnChanges(changes: SimpleChanges) {
        if (changes['visible'] && this.visible) this.load();
    }

    // Mỗi lần mở đọc lại từ BE để số đạt / không đạt theo đánh giá mới nhất
    private load() {
        this.data = null;
        this._receiveService
            .findReport(this.registrationId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res, false)) return;
                this.data = res.data;
                const saved = res.data.saved;
                this.form.reset({
                    symbolNo: saved?.symbolNo ?? '',
                    placeName: saved?.placeName ?? '',
                    agencyProposal: saved?.agencyProposal ?? '',
                    approverProposal: saved?.approverProposal ?? '',
                });
                if (this.editable) this.form.enable();
                else this.form.disable();
            });
    }

    close() {
        this.visible = false;
        this.visibleChange.emit(false);
    }

    save() {
        if (this.isFormInvalid()) return;
        this.saving = true;
        this._receiveService
            .saveReport(this.registrationId, this.form.getRawValue() as ISaveProcessReport)
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã lưu báo cáo xử lý nghiệp vụ')) this.close();
            });
    }

    // Tải theo phần đã lưu ở BE; đang sửa mà chưa lưu thì bấm Lưu trước
    download() {
        this.downloadFile(this._receiveService.exportReport(this.registrationId));
    }

    private downloadFile(request: Observable<HttpResponse<Blob>>) {
        request.pipe(takeUntilDestroyed(this._destroyRef)).subscribe(async (response) => {
            const error = await readErrorResponse(response);
            if (error) {
                this.isResponseSucceed(error);
                return;
            }
            Utils.makeDownload(response, this._receiveService.api);
        });
    }
}
