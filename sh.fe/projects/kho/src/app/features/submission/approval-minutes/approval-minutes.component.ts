import { Component, DestroyRef, EventEmitter, inject, Input, Output } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AppSelectComponent, BaseComponent, SharedImports, StatusBadge } from '@app/ui';
import { CheckboxModule } from 'primeng/checkbox';
import { DialogModule } from 'primeng/dialog';
import { EMPTY, finalize, switchMap } from 'rxjs';
import { IViewMinutes } from '@/models/submission-approval.model';
import { IViewTemplate } from '@/models/template.model';
import { SubmissionApprovalService } from '@/services/submission-approval.service';
import { TemplateService } from '@/services/template.service';
import { PdfViewerComponent } from '@/shared/components/pdf-viewer/pdf-viewer.component';
import { SIGNING_BATCH_ID_PARAM, SIGNING_BATCH_URL, TEMPLATE_KIND } from '@/shared/constants/digital-signature.constants';
import { 
    APPROVAL_MAX_LENGTH,
    MINUTES_FILE_VERSION,
    MINUTES_KIND,
    MINUTES_KINDS,
    MINUTES_SIGNED_ACCEPT,
    MINUTES_STATUS,
    minutesBadge,
    RETURN_ZIP_STATUS,
} from '@/shared/constants/submission.constants';

type MinutesRow = { kind: number; label: string; templateCode: string; minutes?: IViewMinutes };

// Tab Văn bản phê duyệt (TT05 Đ25): nhập ô và sinh từng văn bản từ biểu mẫu, ký một / nhiều qua màn Ký số, xem và tải bản mới nhất
@Component({
    selector: 'app-approval-minutes',
    imports: [SharedImports, StatusBadge, DialogModule, CheckboxModule, AppSelectComponent, PdfViewerComponent],
    templateUrl: './approval-minutes.component.html',
})
export class ApprovalMinutesComponent extends BaseComponent {
    private readonly _approvalService = inject(SubmissionApprovalService);
    private readonly _templateService = inject(TemplateService);
    private readonly _destroyRef = inject(DestroyRef);

    @Input({ required: true }) registrationId!: number;
    // Viên chức tiếp nhận không nhập ô / ký
    @Input() readonly = false;
    // Nộp trực tiếp: lưu trữ tải lên hộ bản cơ quan nộp đã ký
    @Input() isDirect = false;
    @Output() countChange = new EventEmitter<number>();

    readonly badge = minutesBadge;
    readonly status = MINUTES_STATUS;
    readonly kind = MINUTES_KIND;
    readonly accept = MINUTES_SIGNED_ACCEPT;
    readonly inputMaxLength = APPROVAL_MAX_LENGTH.MINUTES_INPUT;

    rows: MinutesRow[] = [];
    selectedIds = new Set<number>();
    generating = false;
    uploadingId: number | null = null;
    requestingZip = false;

    inputVisible = false;
    inputRow: MinutesRow | null = null;
    inputValues: Record<string, string> = {};
    inputTouched = false;
    saving = false;

    signVisible = false;
    signIds: number[] = [];
    templates: IViewTemplate[] = [];
    templateId: number | null = null;
    creatingBatch = false;

    pdfVisible = false;
    pdfTitle = '';
    pdfUrl: string | null = null;
    pdfError: string | null = null;

    override ngOnInit(): void {
        this.load();
    }

    get hasDraft() {
        return this.rows.some((row) => row.minutes?.status === MINUTES_STATUS.DRAFT);
    }

    load() {
        this.loading = true;
        this._approvalService
            .findMinutes(this.registrationId)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.rows = MINUTES_KINDS.map((item) => ({
                    kind: item.value,
                    label: item.label,
                    templateCode: item.templateCode,
                    minutes: res.data.find((minutes) => minutes.kind === item.value),
                }));
                this.selectedIds = new Set([...this.selectedIds].filter((id) => this.rows.some((row) => row.minutes?.id === id && this.canSign(row))));
                this.countChange.emit(res.data.length);
            });
    }

    // Đã sinh PDF và lưu trữ chưa ký thì ký được
    canSign(row: MinutesRow) {
        return !this.readonly && !!row.minutes?.hasFile && row.minutes.status === MINUTES_STATUS.DRAFT;
    }

    emptyText(kind: number) {
        if (kind === MINUTES_KIND.RETURN) return 'Không áp dụng · không có hồ sơ trả lại';
        return this.isDirect ? 'Đã lập ở bước nộp gói, tải ở Hồ sơ quá trình' : 'Không áp dụng · đăng ký trực tuyến';
    }

    canUploadAgencySigned(row: MinutesRow) {
        return this.isDirect && !!row.minutes?.needAgencySign && row.minutes.hasSignedFile;
    }

    onAgencySignedSelected(event: Event, minutesId: number) {
        const input = event.target as HTMLInputElement;
        const file = input.files?.[0];
        input.value = '';
        if (!file) return;
        this.uploadingId = minutesId;
        this._approvalService
            .uploadAgencySigned(minutesId, file)
            .pipe(
                finalize(() => (this.uploadingId = null)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã tải lên bản cơ quan ký')) this.load();
            });
    }

    // Link tải là link tạm nên lấy mới lúc bấm; chưa có hoặc lần nén trước lỗi thì yêu cầu nén
    downloadReturnZip() {
        this.requestingZip = true;
        this._approvalService
            .requestReturnZip(this.registrationId)
            .pipe(
                finalize(() => (this.requestingZip = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                if (res.data.status === RETURN_ZIP_STATUS.READY) window.open(res.data.downloadUrl, '_blank', 'noopener');
                else this.messageWarning('Đang nén hồ sơ không đạt, bấm tải lại sau ít phút');
            });
    }

    toggle(id: number, checked: boolean) {
        if (checked) this.selectedIds.add(id);
        else this.selectedIds.delete(id);
    }

    openInput(row: MinutesRow) {
        this.inputRow = row;
        this.inputValues = Object.fromEntries(row.minutes!.fields.map((field) => [field.key, field.value ?? '']));
        this.inputTouched = false;
        this.inputVisible = true;
    }

    saveInput() {
        this.inputTouched = true;
        const minutes = this.inputRow!.minutes!;
        if (minutes.fields.some((field) => field.required && !this.inputValues[field.key].trim())) return;
        const values = Object.fromEntries(Object.entries(this.inputValues).map(([key, value]) => [key, value.trim() || null]));
        this.saving = true;
        this._approvalService
            .saveMinutesInput(minutes.id, values)
            .pipe(
                switchMap((res) => (this.isResponseSucceed(res) ? this._approvalService.generateMinutes(this.registrationId, minutes.kind) : EMPTY)),
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res, true, 'Đã lưu và sinh văn bản')) return;
                this.inputVisible = false;
                this.load();
            });
    }

    // Dựng lại mọi văn bản Nháp theo biểu mẫu và ô đã lưu; thiếu ô thì BE báo đủ tên ô thiếu
    generateAll() {
        this.generating = true;
        this._approvalService
            .generateMinutes(this.registrationId)
            .pipe(
                finalize(() => (this.generating = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã sinh lại các văn bản chưa ký')) this.load();
            });
    }

    openSign(ids: number[]) {
        this.signIds = ids;
        this.signVisible = true;
        if (this.templates.length) return;
        this._templateService
            .findPaging({ pageNumber: this.START_PAGE_NUMBER, pageSize: -1, keyword: '' })
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.templates = res.data.items.filter((template) => template.kind !== TEMPLATE_KIND.COPY);
                this.templateId = (this.templates.find((template) => template.kind === TEMPLATE_KIND.STANDARD) ?? this.templates[0])?.id ?? null;
            });
    }

    signSelected() {
        this.openSign([...this.selectedIds]);
    }

    createBatch() {
        if (!this.templateId) return;
        this.creatingBatch = true;
        this._approvalService
            .createSigningBatch(this.signIds, this.templateId)
            .pipe(
                finalize(() => (this.creatingBatch = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) this.openBatch(res.data);
            });
    }

    openBatch(batchId: number) {
        this.router.navigate([SIGNING_BATCH_URL], { queryParams: { [SIGNING_BATCH_ID_PARAM]: batchId } });
    }

    // URL tạm lấy mới mỗi lần mở
    view(row: MinutesRow) {
        this.pdfTitle = row.label;
        this.pdfUrl = null;
        this.pdfError = null;
        this.pdfVisible = true;
        this._approvalService
            .findMinutesFileUrl(row.minutes!.id, this.latestVersion(row.minutes!))
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res, false)) this.pdfUrl = res.data.url;
                else this.pdfError = res.message || 'Không lấy được tệp PDF của văn bản này.';
            });
    }

    download(row: MinutesRow) {
        this._approvalService
            .findMinutesFileUrl(row.minutes!.id, this.latestVersion(row.minutes!))
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) window.open(res.data.url, '_blank', 'noopener');
            });
    }

    private latestVersion(minutes: IViewMinutes) {
        if (minutes.hasAgencySignedFile) return MINUTES_FILE_VERSION.AGENCY_SIGNED;
        return minutes.hasSignedFile ? MINUTES_FILE_VERSION.SIGNED : MINUTES_FILE_VERSION.GENERATED;
    }
}
