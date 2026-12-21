import { Component, DestroyRef, inject, Input } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { BaseComponent, SharedImports, Utils } from '@app/ui';
import { finalize, Subscription, timer } from 'rxjs';
import { IProcessDossier, IProcessDossierFile, IProcessDossierZip } from '@/models/submission-dossier.model';
import { SubmissionDossierService } from '@/services/submission-dossier.service';
import { PROCESS_ZIP_POLL_MS, PROCESS_ZIP_STATUS } from '@/shared/constants/submission.constants';
import { readErrorResponse } from '@/shared/utils/file-response';

// Hồ sơ quá trình thu nộp (TT05 Đ25.5c, d): các bước kèm người làm và văn bản của đăng ký Hoàn thành. Tải ZIP, gửi báo cáo cơ quan quản lý
// nhà nước do màn Tiếp nhận gọi ở đầu trang; màn Phê duyệt chỉ xem
@Component({
    selector: 'app-process-dossier',
    imports: [SharedImports],
    templateUrl: './process-dossier.component.html',
})
export class ProcessDossierComponent extends BaseComponent {
    private readonly _dossierService = inject(SubmissionDossierService);
    private readonly _destroyRef = inject(DestroyRef);
    private _pollSubscription?: Subscription;

    @Input({ required: true }) registrationId!: number;

    dossier: IProcessDossier | null = null;
    downloadingFile: IProcessDossierFile | null = null;
    zip: IProcessDossierZip | null = null;
    zipping = false;
    reporting = false;

    override ngOnInit(): void {
        this.load();
    }

    get zipLabel() {
        return this.zipping && this.zip?.status === PROCESS_ZIP_STATUS.RUNNING ? `Đang nén ${this.zip.progress ?? 0}%` : 'Tải hồ sơ quá trình';
    }

    load() {
        this.loading = true;
        this._dossierService
            .findById(this.registrationId)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) this.dossier = res.data;
            });
    }

    download(file: IProcessDossierFile) {
        this.downloadingFile = file;
        this._dossierService
            .downloadFile(this.registrationId, file)
            .pipe(
                finalize(() => (this.downloadingFile = null)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe(async (response) => {
                const error = await readErrorResponse(response);
                if (error) this.isResponseSucceed(error);
                else Utils.makeDownload(response, this._dossierService.api);
            });
    }

    // Mỗi lần bấm nén lại để có bản ký mới nhất, hỏi tiến độ tới khi xong rồi tự tải
    downloadZip() {
        this.zipping = true;
        this._dossierService
            .requestZip(this.registrationId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe({
                next: (res) => (this.isResponseSucceed(res) ? this.applyZip(res.data) : (this.zipping = false)),
                error: () => (this.zipping = false),
            });
    }

    sendReport() {
        const message = this.dossier?.reportedDate
            ? 'Đăng ký này đã gửi báo cáo. Gửi lại cho cơ quan quản lý nhà nước và ghi ngày gửi mới?'
            : 'Gửi báo cáo kết quả thu nộp cho cơ quan quản lý nhà nước bằng thông báo và thư điện tử?';
        this.confirmAction({ header: 'Gửi báo cáo', message }, () => {
            this.reporting = true;
            this._dossierService
                .sendReport(this.registrationId)
                .pipe(
                    finalize(() => (this.reporting = false)),
                    takeUntilDestroyed(this._destroyRef),
                )
                .subscribe((res) => {
                    if (!this.isResponseSucceed(res)) return;
                    this.messageSuccess(`Đã gửi thông báo cho ${res.data.recipientCount} người, ${res.data.mailSentCount} thư điện tử`);
                    this.load();
                });
        });
    }

    private applyZip(zip: IProcessDossierZip) {
        this.zip = zip;
        this._pollSubscription?.unsubscribe();
        if (zip.status === PROCESS_ZIP_STATUS.WAITING || zip.status === PROCESS_ZIP_STATUS.RUNNING) {
            this._pollSubscription = timer(PROCESS_ZIP_POLL_MS)
                .pipe(takeUntilDestroyed(this._destroyRef))
                .subscribe(() => this.pollZip());
            return;
        }
        this.zipping = false;
        // Link tạm trả tệp đính kèm nên trang không chuyển đi; mở tab mới sau lúc chờ nén sẽ bị trình duyệt chặn
        if (zip.downloadUrl) window.location.assign(zip.downloadUrl);
        else this.messageError(zip.errorMessage ?? 'Không nén được hồ sơ quá trình');
    }

    private pollZip() {
        this._dossierService
            .findZip(this.registrationId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe({
                next: (res) => (this.isResponseSucceed(res) ? this.applyZip(res.data) : (this.zipping = false)),
                error: () => (this.zipping = false),
            });
    }
}
