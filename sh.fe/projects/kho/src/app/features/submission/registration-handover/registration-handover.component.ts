import { HttpResponse } from '@angular/common/http';
import { Component, DestroyRef, EventEmitter, inject, Input, OnChanges, Output, SimpleChanges } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { AppCalendarComponent, AppInputNumberComponent, AppInputTextComponent, BaseComponent, SharedImports, Utils } from '@app/ui';
import { DialogModule } from 'primeng/dialog';
import { finalize, Observable } from 'rxjs';
import { IHandover, ISaveHandover } from '@/models/submission-registration.model';
import { SubmissionRegistrationService } from '@/services/submission-registration.service';
import { HANDOVER_MAX_LENGTH } from '@/shared/constants/submission.constants';
import { readErrorResponse } from '@/shared/utils/file-response';

// Hộp Biên bản thu nộp khi nộp trực tiếp (TT05 Đ22.2đ, mẫu BB_NHANGOI): phần hệ thống tự điền chỉ đọc, viên chức nhập phần còn lại,
// Lưu giữ trên đăng ký; Lưu và tải dựng DOCX mới từ mẫu hiện hành
@Component({
    selector: 'app-registration-handover',
    imports: [SharedImports, DialogModule, AppInputTextComponent, AppInputNumberComponent, AppCalendarComponent],
    templateUrl: './registration-handover.component.html',
})
export class RegistrationHandoverComponent extends BaseComponent implements OnChanges {
    private readonly _registrationService = inject(SubmissionRegistrationService);
    private readonly _destroyRef = inject(DestroyRef);

    @Input({ required: true }) registrationId!: number;
    @Input() visible = false;
    @Output() visibleChange = new EventEmitter<boolean>();

    readonly maxLength = HANDOVER_MAX_LENGTH;
    data: IHandover | null = null;
    saving = false;

    override form = new FormGroup({
        symbolNo: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
        placeName: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
        handoverTime: new FormControl<string | null>(null, Validators.required),
        deviceCount: new FormControl<number | null>(null, Validators.required),
        deviceDescription: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
        deliveredBy: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
        receivedBy: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
        note: new FormControl('', { nonNullable: true }),
    });

    // Không nạp ở (onShow) của p-dialog: PrimeNG phát sự kiện đó ngoài zone, dữ liệu về mà hộp không vẽ lại
    ngOnChanges(changes: SimpleChanges) {
        if (changes['visible'] && this.visible) this.load();
    }

    // Mỗi lần mở đọc lại từ BE để phần tự điền (số hồ sơ, dung lượng) theo gói Hợp lệ mới nhất
    private load() {
        this.data = null;
        this._registrationService
            .findHandover(this.registrationId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res, false)) return;
                this.data = res.data;
                const saved = res.data.saved;
                this.form.reset({
                    symbolNo: saved?.symbolNo ?? '',
                    placeName: saved?.placeName ?? '',
                    handoverTime: saved?.handoverTime ?? null,
                    deviceCount: saved?.deviceCount ?? null,
                    deviceDescription: saved?.deviceDescription ?? '',
                    deliveredBy: saved?.deliveredBy ?? '',
                    receivedBy: saved?.receivedBy ?? '',
                    note: saved?.note ?? '',
                });
                if (!res.data.hasPassedPackage) this.form.disable();
                else this.form.enable();
            });
    }

    close() {
        this.visible = false;
        this.visibleChange.emit(false);
    }

    save(download: boolean) {
        if (this.isFormInvalid()) return;
        this.saving = true;
        this._registrationService
            .saveHandover(this.registrationId, this.form.getRawValue() as ISaveHandover)
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res, false)) return;
                if (!download) {
                    this.messageSuccess('Đã lưu biên bản thu nộp');
                    this.close();
                    return;
                }
                this.download(this._registrationService.exportHandoverReport(this.registrationId));
            });
    }

    private download(request: Observable<HttpResponse<Blob>>) {
        request.pipe(takeUntilDestroyed(this._destroyRef)).subscribe(async (response) => {
            const error = await readErrorResponse(response);
            if (error) {
                this.isResponseSucceed(error);
                return;
            }
            Utils.makeDownload(response, this._registrationService.api);
            this.close();
        });
    }
}
