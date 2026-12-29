import { Component, DestroyRef, inject, Input, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, Validators } from '@angular/forms';
import { BaseComponent, CellViewTypes, DataTable, IColumn, ITableEvent, PageHeader, SharedImports, StatusBadge, TableEventTypes } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { DialogModule } from 'primeng/dialog';
import { PaginatorState } from 'primeng/paginator';
import { TabsModule } from 'primeng/tabs';
import { TextareaModule } from 'primeng/textarea';
import { finalize } from 'rxjs';
import { IReceiveSummary, IReviewDocument, IViewReceiveDocument, IViewReceiveDossier } from '@/models/submission-receive.model';
import { IRegistrationDetail } from '@/models/submission-registration.model';
import { ArchiveDossierService } from '@/services/archive-dossier.service';
import { SubmissionReceiveService } from '@/services/submission-receive.service';
import { SubmissionRegistrationService } from '@/services/submission-registration.service';
import { PdfViewerComponent } from '@/shared/components/pdf-viewer/pdf-viewer.component';
import { archiveDuplicateUrl, DUPLICATE_DECISION, findBadge } from '@/shared/constants/archive.constants';
import {
    RECEIVE_MAX_LENGTH,
    RECEIVE_PAGE_SIZE,
    RECEIVE_URL,
    REGISTRATION_STATUS,
    REGISTRATION_STATUSES,
    REVIEW_RESULT,
    REVIEW_RESULTS,
    SUBMIT_METHOD,
} from '@/shared/constants/submission.constants';
import { ApprovalMinutesComponent } from '../approval-minutes/approval-minutes.component';
import { ProcessDossierComponent } from '../process-dossier/process-dossier.component';
import { RegistrationViewComponent } from '../registration-view/registration-view.component';
import { ReceiveReportComponent } from './receive-report.component';

const TABS = { INFO: 'info', CATALOG: 'catalog', RESULT: 'result', MINUTES: 'minutes', PROCESS: 'process', HISTORY: 'history' } as const;
const RIGHT = 'text-align: right';
const NOWRAP = 'white-space: nowrap';

type DossierRow = IViewReceiveDossier & { duplicateText: string; warningText: string };
// Lý do đang gõ của văn bản chọn Không đạt, chưa lưu
type DocumentRow = IViewReceiveDocument & { draftResult?: number; draftReason: string };

// Tiếp nhận và xử lý nghiệp vụ một đăng ký: 10 thông tin TT05 Đ23.1, nút Tiếp nhận khi Chờ tiếp nhận; khi Đang xử lý đánh giá từng văn bản
// Đạt / Không đạt (Đ24.2), Không đạt cả hồ sơ, quyết trùng ở màn so trùng, lập báo cáo và trình (Đ24.4); Đã trình trở đi chỉ đọc;
// Hoàn thành thì chia tab và lập hồ sơ quá trình (Đ25.5c, d)
@Component({
    selector: 'app-receive-detail',
    imports: [
        SharedImports,
        PageHeader,
        StatusBadge,
        DataTable,
        DialogModule,
        TabsModule,
        TextareaModule,
        PdfViewerComponent,
        ReceiveReportComponent,
        RegistrationViewComponent,
        ApprovalMinutesComponent,
        ProcessDossierComponent,
    ],
    templateUrl: './receive-detail.component.html',
})
export class ReceiveDetailComponent extends BaseComponent {
    private readonly _receiveService = inject(SubmissionReceiveService);
    private readonly _registrationService = inject(SubmissionRegistrationService);
    private readonly _archiveDossierService = inject(ArchiveDossierService);
    private readonly _destroyRef = inject(DestroyRef);

    // Màn Phê duyệt nhúng bảng kết quả để xem: ẩn đầu trang, 10 thông tin và mọi thao tác
    @Input() embeddedRegistrationId?: number;

    readonly reasonMaxLength = RECEIVE_MAX_LENGTH.REVIEW_REASON;
    readonly reviewResult = REVIEW_RESULT;

    readonly tabs = TABS;
    readonly processDossier = viewChild(ProcessDossierComponent);

    registrationId = 0;
    detail: IRegistrationDetail | null = null;
    activeTab: string = TABS.PROCESS;
    minutesCount: number | null = null;
    summary: IReceiveSummary | null = null;
    breadcrumbs: MenuItem[] = [{ label: 'Thu nộp' }, { label: 'Tiếp nhận', routerLink: RECEIVE_URL }];
    acting = false;

    dossiers: DossierRow[] = [];
    dossierLoading = false;
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = RECEIVE_PAGE_SIZE;
    dossierTotal = 0;

    // Mở một hồ sơ một lúc: khung văn bản dưới dòng đó
    selectedDossier: DossierRow | null = null;
    expandedDossierKeys: Record<string, boolean> = {};
    documents: DocumentRow[] = [];
    documentLoading = false;

    pdfVisible = false;
    pdfTitle = '';
    pdfUrl: string | null = null;
    pdfError: string | null = null;

    dossierFailVisible = false;
    dossierReason = new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(RECEIVE_MAX_LENGTH.REVIEW_REASON)] });

    reportVisible = false;

    readonly dossierColumns: IColumn<DossierRow>[] = [
        { header: 'Mã hồ sơ', field: 'fileCode', cellStyle: 'font-weight: 600; ' + NOWRAP },
        { header: 'Tiêu đề', field: 'title' },
        { header: 'Văn bản', field: 'documentCount', headerContainerStyle: RIGHT, cellStyle: RIGHT },
        { header: 'Trùng', field: 'duplicateText', clickable: true, cellStyle: NOWRAP },
        { header: 'Cảnh báo', field: 'warningText', headerContainerStyle: RIGHT, cellStyle: RIGHT },
        {
            header: 'Kết quả',
            field: 'result',
            cellViewType: CellViewTypes.BADGE,
            badge: (row) =>
                row.result
                    ? findBadge(REVIEW_RESULTS, row.result)
                    : { label: `${row.documentCount - row.unreviewedDocumentCount} / ${row.documentCount} đã đánh giá`, tone: 'gray' },
        },
    ];

    override ngOnInit(): void {
        if (this.embeddedRegistrationId) {
            this.registrationId = this.embeddedRegistrationId;
            this.loadSummary();
            this.loadDossiers();
            return;
        }
        this._activatedRoute.paramMap.pipe(takeUntilDestroyed(this._destroyRef)).subscribe((params) => {
            this.registrationId = Number(params.get('registrationId'));
            // Gỡ các tab của đăng ký trước để tab dựng lại theo đăng ký mới
            this.summary = null;
            this.detail = null;
            this.selectedDossier = null;
            this.expandedDossierKeys = {};
            this.loadSummary();
            this.loadDossiers();
        });
    }

    get title() {
        return this.summary?.code ?? 'Tiếp nhận';
    }

    get statusBadge() {
        return findBadge(REGISTRATION_STATUSES, this.summary!.status);
    }

    get isWaitingReceive() {
        return this.summary?.status === REGISTRATION_STATUS.WAITING_RECEIVE;
    }

    // Đánh giá, quyết trùng, sửa báo cáo, trình chỉ khi Đang xử lý
    get isProcessing() {
        return !this.embeddedRegistrationId && this.summary?.status === REGISTRATION_STATUS.PROCESSING;
    }

    // Hoàn thành ở màn Tiếp nhận thì chia tab; bảng kết quả nhúng trong tab không chia nữa
    get isCompleted() {
        return !this.embeddedRegistrationId && this.summary?.status === REGISTRATION_STATUS.COMPLETED;
    }

    get isDirect() {
        return this.detail?.submitMethod === SUBMIT_METHOD.DIRECT;
    }

    get isProposed() {
        return this.summary?.status === REGISTRATION_STATUS.PROPOSED;
    }

    // Người phê duyệt trả về thì người tiếp nhận phải thấy lý do của lần trả gần nhất
    get sentBackNote() {
        if (!this.isProcessing) return null;
        const sentBacks = (this.detail?.histories ?? []).filter(
            (history) => history.fromStatus === REGISTRATION_STATUS.PROPOSED && history.toStatus === REGISTRATION_STATUS.PROCESSING,
        );
        return sentBacks.sort((a, b) => b.createdDate.localeCompare(a.createdDate))[0]?.note ?? null;
    }

    // Hồ sơ Không tiếp nhận vì trùng: Không đạt, không đánh giá văn bản
    get selectedRejected() {
        return this.selectedDossier?.duplicateDecision === DUPLICATE_DECISION.REJECT;
    }

    get unreviewedDocuments() {
        return this.documents.filter((document) => !document.result);
    }

    loadSummary() {
        this._receiveService
            .findSummary(this.registrationId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.summary = res.data;
                this.breadcrumbs = [{ label: 'Thu nộp' }, { label: 'Tiếp nhận', routerLink: RECEIVE_URL }, { label: res.data.code ?? '' }];
                if (this.isCompleted || this.isProcessing) this.loadDetail();
            });
    }

    loadDetail() {
        this._registrationService
            .findById(this.registrationId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) this.detail = res.data;
            });
    }

    loadDossiers() {
        this.dossierLoading = true;
        this._receiveService
            .findDossiers(this.registrationId, { pageNumber: this.pageNumber, pageSize: this.pageSize })
            .pipe(
                finalize(() => (this.dossierLoading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.dossiers = res.data.items.map((item) => ({
                    ...item,
                    duplicateText: !item.isDuplicate ? '' : item.duplicateDecisionName ? `Đã quyết: ${item.duplicateDecisionName.toLowerCase()}` : 'Trùng mã trong kho',
                    warningText: item.warnings.length ? String(item.warnings.length) : '',
                }));
                this.dossierTotal = res.data.totalItems;
                // Giữ hồ sơ đang mở theo số liệu mới
                if (this.selectedDossier) this.selectedDossier = this.dossiers.find((item) => item.id === this.selectedDossier!.id) ?? this.selectedDossier;
            });
    }

    onPageChange(event: PaginatorState) {
        this.pageNumber = (event.page ?? 0) + 1;
        this.pageSize = event.rows ?? this.pageSize;
        // Hồ sơ đang mở nằm ở trang cũ: đóng lại
        this.selectedDossier = null;
        this.expandedDossierKeys = {};
        this.loadDossiers();
    }

    onDossierAction(event: ITableEvent<DossierRow>) {
        const dossier = event.row!;
        switch (event.type) {
            case TableEventTypes.ROW_EXPAND:
                this.selectedDossier = dossier;
                this.documents = [];
                this.loadDocuments();
                break;
            case TableEventTypes.ROW_COLLAPSE:
                if (this.selectedDossier?.id === dossier.id) this.selectedDossier = null;
                break;
            case TableEventTypes.CELL_CLICK:
                if (event.field === 'duplicateText' && dossier.isDuplicate && !this.embeddedRegistrationId) {
                    this.router.navigate([archiveDuplicateUrl(dossier.id)], { queryParams: { returnUrl: `${RECEIVE_URL}/${this.registrationId}` } });
                }
                break;
        }
    }

    loadDocuments() {
        const dossierId = this.selectedDossier!.id;
        this.documentLoading = true;
        this._receiveService
            .findDocuments(dossierId)
            .pipe(
                finalize(() => (this.documentLoading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.selectedDossier?.id !== dossierId || !this.isResponseSucceed(res)) return;
                this.documents = res.data.map((document) => ({ ...document, draftReason: document.reason ?? '' }));
            });
    }

    // Văn bản hiện kết quả nháp (đang chọn Không đạt chưa có lý do) trước kết quả đã lưu
    shownResult(document: DocumentRow) {
        return document.draftResult ?? document.result;
    }

    // Đạt lưu ngay; Không đạt mở ô lý do, lưu khi rời ô
    choose(document: DocumentRow, result: number) {
        if (!this.isProcessing || this.selectedRejected) return;
        if (result === REVIEW_RESULT.PASSED) {
            document.draftResult = undefined;
            this.saveReviews([{ documentId: document.id, result, reason: null }]);
            return;
        }
        document.draftResult = result;
        if (document.draftReason.trim()) this.saveFailed(document);
    }

    saveFailed(document: DocumentRow) {
        const reason = document.draftReason.trim();
        if (this.shownResult(document) !== REVIEW_RESULT.FAILED || !reason || reason === document.reason) return;
        this.saveReviews([{ documentId: document.id, result: REVIEW_RESULT.FAILED, reason }]);
    }

    passRemaining() {
        const items = this.unreviewedDocuments.filter((document) => !document.draftResult).map((document) => ({ documentId: document.id, result: REVIEW_RESULT.PASSED, reason: null }));
        if (items.length) this.saveReviews(items);
    }

    private saveReviews(items: IReviewDocument[]) {
        this.acting = true;
        this._receiveService
            .reviewDocuments(this.selectedDossier!.id, items)
            .pipe(
                finalize(() => (this.acting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res, false)) return;
                this.refreshAfterReview();
            });
    }

    openDossierFail() {
        this.dossierReason.reset(this.selectedDossier?.dossierReason ?? '');
        this.dossierFailVisible = true;
    }

    saveDossierFail() {
        if (this.dossierReason.invalid || !this.dossierReason.value.trim()) {
            this.dossierReason.markAsTouched();
            return;
        }
        this.reviewDossier(true, this.dossierReason.value.trim());
    }

    clearDossierFail() {
        this.reviewDossier(false, null);
    }

    private reviewDossier(failed: boolean, reason: string | null) {
        this.acting = true;
        this._receiveService
            .reviewDossier(this.selectedDossier!.id, { failed, reason })
            .pipe(
                finalize(() => (this.acting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res, false)) return;
                this.dossierFailVisible = false;
                this.refreshAfterReview();
            });
    }

    private refreshAfterReview() {
        this.loadSummary();
        this.loadDossiers();
        this.loadDocuments();
    }

    // URL tạm: lấy mới mỗi lần mở, không lưu lại; mở tệp ghi nhật ký truy cập ở BE
    openPdf(document: DocumentRow) {
        this.pdfTitle = `${document.docId}${document.subject ? ' · ' + document.subject : ''}`;
        this.pdfUrl = null;
        this.pdfError = null;
        this.pdfVisible = true;
        this._archiveDossierService
            .findDocumentFileUrl(document.id)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res, false)) this.pdfUrl = res.data.url;
                else this.pdfError = 'Không lấy được tệp PDF của văn bản này.';
            });
    }

    receive() {
        this.confirmAction({ header: 'Tiếp nhận', message: 'Tiếp nhận hồ sơ, tài liệu của đăng ký này? Hạn phê duyệt tính từ hôm nay và cơ quan nộp được báo.' }, () => {
            this.acting = true;
            this._receiveService
                .receive(this.registrationId)
                .pipe(
                    finalize(() => (this.acting = false)),
                    takeUntilDestroyed(this._destroyRef),
                )
                .subscribe((res) => {
                    if (this.isResponseSucceed(res, true, 'Đã tiếp nhận')) this.loadSummary();
                });
        });
    }

    submit() {
        this.confirmAction({ header: 'Trình phê duyệt', message: 'Trình kết quả xử lý nghiệp vụ cho người phê duyệt? Sau khi trình không sửa được đánh giá và báo cáo.' }, () => {
            this.acting = true;
            this._receiveService
                .submit(this.registrationId)
                .pipe(
                    finalize(() => (this.acting = false)),
                    takeUntilDestroyed(this._destroyRef),
                )
                .subscribe((res) => {
                    if (this.isResponseSucceed(res, true, 'Đã trình phê duyệt')) this.loadSummary();
                });
        });
    }

    resultBadge(result: number) {
        return findBadge(REVIEW_RESULTS, result);
    }

    back() {
        this.router.navigateByUrl(RECEIVE_URL);
    }
}
