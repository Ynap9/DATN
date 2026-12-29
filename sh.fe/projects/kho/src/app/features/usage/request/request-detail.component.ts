import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { FormControl, Validators } from '@angular/forms';
import { AppInputTextComponent, BaseComponent, IBaseResponse, IBaseResponseWithData, ITableBadge, PageHeader, SharedImports, StatusBadge } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { DialogModule } from 'primeng/dialog';
import { RadioButtonModule } from 'primeng/radiobutton';
import { CheckboxModule } from 'primeng/checkbox';
import { filter, finalize, merge, Observable, Subscription, switchMap } from 'rxjs';
import { RealtimeService } from '@/core/realtime/realtime.service';
import { IBackgroundTaskUpdatedEvent } from '@/models/background-task.model';
import { IUsageCopy, IUsageCopyTaskResult } from '@/models/usage-copy.model';
import { IUsageInfoExtraFile, IUsageRequestDetail, IUsageRequestItem } from '@/models/usage-request.model';
import { BackgroundTaskService } from '@/services/background-task.service';
import { SharedService } from '@/services/shared.service';
import { UsageCopyService } from '@/services/usage-copy.service';
import { UsageInfoService } from '@/services/usage-info.service';
import { UsageRequestService } from '@/services/usage-request.service';
import { findBadge } from '@/shared/constants/archive.constants';
import { BACKGROUND_TASK_STATUS } from '@/shared/constants/background-task.constants';
import { SIGNING_BATCH_ID_PARAM, SIGNING_BATCH_URL, TEMPLATE_KIND } from '@/shared/constants/digital-signature.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { REALTIME_EVENT } from '@/shared/constants/realtime.constants';
import {
    AUTH_TYPE,
    COPY_FORMAT,
    COPY_KIND,
    COPY_STATUS,
    COPY_STATUSES,
    INFO_RESULT_EXTRA_ACCEPT,
    INFO_RESULT_EXTRAS_LIMIT,
    INFO_RESULT_MAX_BYTES,
    INFO_RESULT_PDF_ACCEPT,
    PAPER_DELIVERY_METHODS,
    REQUEST_ITEM_DECIDED_STATUSES,
    REQUEST_ITEM_GRANTED_STATUSES,
    REQUEST_ITEM_STATUS,
    REQUEST_ITEM_STATUSES,
    REQUEST_KIND,
    REQUEST_MAX_LENGTH,
    REQUEST_OPEN_STATUSES,
    REQUEST_STATUS,
    REQUEST_STATUSES,
    USAGE_REQUEST_URL,
} from '@/shared/constants/usage.constants';
import { pollWhileDisconnected } from '@/shared/utils/realtime-poll';
import { UsageRequestHistoryComponent } from '../shared/usage-request-history.component';
import { UsageRequestInfoComponent } from '../shared/usage-request-info.component';
import { UsageTemplateDialogComponent } from '../shared/usage-template-dialog.component';

interface IReviewDraft {
    agree: boolean | null;
    opinion: string;
    reason: string;
}

interface IDecisionRow {
    item: IUsageRequestItem;
    agree: boolean;
    text: string;
}

// Bản đã cấp (còn hiệu lực hoặc đang tạo) thì không cấp lại; bản Lỗi cấp lại được
const COPY_INACTIVE_STATUSES: number[] = [COPY_STATUS.FAILED];

// Một phiếu yêu cầu phía viên chức (TT05 Đ36, 38–44; TT06 Đ21.2b):
// viên chức xét từng dòng, trình QLNN dòng có điều kiện, trình Lãnh đạo từng đợt, cấp bản sau khi duyệt;
// QLNN cho ý kiến dòng được trình; Lãnh đạo duyệt / trả lại đợt; phiếu cung cấp thông tin có khối lập và duyệt kết quả
@Component({
    selector: 'app-request-detail',
    imports: [SharedImports, PageHeader, StatusBadge, DialogModule, RadioButtonModule, CheckboxModule, AppInputTextComponent, UsageRequestInfoComponent, UsageRequestHistoryComponent],
    templateUrl: './request-detail.component.html',
})
export class RequestDetailComponent extends BaseComponent {
    private readonly _usageRequestService = inject(UsageRequestService);
    private readonly _usageCopyService = inject(UsageCopyService);
    private readonly _usageInfoService = inject(UsageInfoService);
    private readonly _sharedService = inject(SharedService);
    private readonly _realtimeService = inject(RealtimeService);
    private readonly _backgroundTaskService = inject(BackgroundTaskService);
    private readonly _realtimeStatus$ = toObservable(this._realtimeService.status);
    private readonly _destroyRef = inject(DestroyRef);
    private _taskSubscription?: Subscription;

    readonly kinds = REQUEST_KIND;
    readonly itemStatus = REQUEST_ITEM_STATUS;
    readonly maxLength = REQUEST_MAX_LENGTH;
    readonly resultPdfAccept = INFO_RESULT_PDF_ACCEPT;
    readonly resultExtraAccept = INFO_RESULT_EXTRA_ACCEPT;
    readonly canReview = this._sharedService.isGranted(PermissionConstants.FUNCTION_USAGE_REQUEST_REVIEW);
    readonly canApprove = this._sharedService.isGranted(PermissionConstants.FUNCTION_USAGE_REQUEST_APPROVE);
    readonly canState = this._sharedService.isGranted(PermissionConstants.FUNCTION_USAGE_REQUEST_STATE_APPROVE);
    readonly canIssue = this._sharedService.isGranted(PermissionConstants.FUNCTION_COPY_ISSUE);
    readonly canApproveInfo = this._sharedService.isGranted(PermissionConstants.FUNCTION_INFO_APPROVE);

    breadcrumbs: MenuItem[] = [];
    request: IUsageRequestDetail | null = null;
    statusBadge: ITableBadge | null = null;
    copies: IUsageCopy[] = [];
    drafts = new Map<number, IReviewDraft>();
    notFound = false;
    saving = false;
    issuing = false;

    // Duyệt đợt (Lãnh đạo): dòng được đồng ý có thể đổi sang không duyệt kèm lý do
    batchVisible = false;
    batchRows: (IUsageRequestItem & { reject: boolean; reason: string })[] = [];
    readonly returnReason = new FormControl('', { nonNullable: true, validators: [Validators.maxLength(REQUEST_MAX_LENGTH.OPINION)] });

    // Ý kiến QLNN: từng dòng hoặc một ý kiến chung cho mọi dòng đang trình
    stateVisible = false;
    stateRows: IDecisionRow[] = [];
    stateGeneral = false;
    stateGeneralAgree = true;
    stateGeneralOpinion = '';

    // Bản giấy: ghi đã cấp kèm ghi chú
    paperVisible = false;
    readonly paperNote = new FormControl('', { nonNullable: true, validators: [Validators.maxLength(REQUEST_MAX_LENGTH.PAPER_NOTE)] });

    // Phiếu cung cấp thông tin
    infoRejectVisible = false;
    readonly infoReason = new FormControl('', { nonNullable: true, validators: [Validators.maxLength(REQUEST_MAX_LENGTH.OPINION)] });
    infoReturnVisible = false;
    resultFile: File | null = null;
    resultExtras: File[] = [];
    removedExtraKeys: string[] = [];
    readonly resultNote = new FormControl('', { nonNullable: true, validators: [Validators.maxLength(REQUEST_MAX_LENGTH.RESULT_NOTE)] });

    get isOpen() {
        return !!this.request && REQUEST_OPEN_STATUSES.includes(this.request.status);
    }

    get items() {
        return this.request?.items ?? [];
    }

    get hasPendingBatch() {
        return this.items.some((item) => item.batchNo !== null && !item.approvedDate);
    }

    get pendingBatchNo() {
        return this.items.find((item) => item.batchNo !== null && !item.approvedDate)?.batchNo ?? null;
    }

    get atStateItems() {
        return this.items.filter((item) => item.status === REQUEST_ITEM_STATUS.AT_STATE);
    }

    // Dòng có điều kiện viên chức đã đồng ý, chưa trình QLNN (TT05 Đ36.1d)
    get stateCandidates() {
        return this.items.filter((item) => item.isConditional && item.status === REQUEST_ITEM_STATUS.WAITING && item.reviewedDate && !item.approvedDate);
    }

    // Đợt mới gồm dòng đã có ý kiến cuối; còn dòng chưa có ý kiến (kể cả dòng có điều kiện chưa trình QLNN) thì chưa trình được
    get batchCandidates() {
        if (this.hasPendingBatch || this.items.some((item) => !item.approvedDate && item.status === REQUEST_ITEM_STATUS.WAITING)) return [];
        return this.items.filter((item) => !item.approvedDate && REQUEST_ITEM_DECIDED_STATUSES.includes(item.status));
    }

    get nextBatchNo() {
        return Math.max(0, ...this.items.map((item) => item.batchNo ?? 0)) + 1;
    }

    get canConfirmPaid() {
        return this.canReview && !this.request?.paidConfirmedDate && this.items.some((item) => item.approvedDate && REQUEST_ITEM_GRANTED_STATUSES.includes(item.status));
    }

    get hasDraftChanges() {
        return this.items.some((item) => this.isDraftChanged(item));
    }

    // Cấp bản chỉ cho dòng sao đã duyệt, được cấp, chưa có bản còn hiệu lực
    get copyItems() {
        return this.request?.kind === REQUEST_KIND.COPY
            ? this.items.filter((item) => item.approvedDate && REQUEST_ITEM_GRANTED_STATUSES.includes(item.status) && !this.activeCopy(item))
            : [];
    }

    get issueItems() {
        return this.copyItems.filter((item) => item.copyFormat === COPY_FORMAT.DIGITAL && item.authType !== AUTH_TYPE.DIP);
    }

    get dipItems() {
        return this.copyItems.filter((item) => item.copyFormat === COPY_FORMAT.DIGITAL && item.authType === AUTH_TYPE.DIP);
    }

    get paperItems() {
        return this.copyItems.filter((item) => item.copyFormat === COPY_FORMAT.PAPER);
    }

    get signableCopies() {
        return this.copies.filter((copy) => (copy.kind === COPY_KIND.CERTIFIED || copy.kind === COPY_KIND.DIP) && copy.status === COPY_STATUS.WAITING_SIGN);
    }

    // Gói DIP: tệp xác thực đã ký thì đóng gói; lần đóng trước lỗi thì đóng lại
    get packageCopies() {
        return this.copies.filter(
            (copy) => copy.kind === COPY_KIND.DIP && (copy.status === COPY_STATUS.WAITING_PACKAGE || (copy.status === COPY_STATUS.FAILED && !!copy.signedDate)),
        );
    }

    get canReviewInfo() {
        return this.canReview && this.isOpen && this.request?.kind === REQUEST_KIND.INFO && this.atStateItems.length === 0;
    }

    get isProcessing() {
        return this.request?.status === REQUEST_STATUS.PROCESSING;
    }

    get isResultPending() {
        return this.request?.status === REQUEST_STATUS.RESULT_PENDING;
    }

    get canDecideResult() {
        return this.canApproveInfo && this.isResultPending && !this.request?.resultApprovedDate;
    }

    get canResign() {
        const request = this.request;
        return this.canApproveInfo && this.isResultPending && !!request?.resultApprovedDate && request.requiresSigning && !request.isResultSigned;
    }

    get canDeliverPaper() {
        const request = this.request;
        return (
            this.canReview &&
            this.isResultPending &&
            !!request?.resultApprovedDate &&
            PAPER_DELIVERY_METHODS.includes(request.deliveryMethod) &&
            (!request.requiresSigning || request.isResultSigned)
        );
    }

    override ngOnInit(): void {
        this._activatedRoute.paramMap.pipe(takeUntilDestroyed(this._destroyRef)).subscribe((params) => this.load(Number(params.get('id'))));
    }

    back() {
        this.router.navigateByUrl(USAGE_REQUEST_URL);
    }

    itemBadge(item: IUsageRequestItem): ITableBadge {
        return findBadge(REQUEST_ITEM_STATUSES, item.status);
    }

    copyBadge(copy: IUsageCopy): ITableBadge {
        return findBadge(COPY_STATUSES, copy.status);
    }

    pageText(item: IUsageRequestItem) {
        return item.fromPage ? `tr. ${item.fromPage} – ${item.toPage}` : 'cả văn bản';
    }

    approvalText(item: IUsageRequestItem) {
        if (item.approvedDate) return `Đợt ${item.batchNo} · ${REQUEST_ITEM_GRANTED_STATUSES.includes(item.status) ? 'Đã duyệt' : 'Không duyệt'}`;
        if (item.batchNo) return `Đợt ${item.batchNo} · Chờ duyệt`;
        return '';
    }

    // Bản mới nhất của dòng, bỏ qua bản Lỗi
    activeCopy(item: IUsageRequestItem) {
        return this.copies.filter((copy) => copy.requestItemId === item.id && !COPY_INACTIVE_STATUSES.includes(copy.status)).at(-1) ?? null;
    }

    lastCopy(item: IUsageRequestItem) {
        return this.copies.filter((copy) => copy.requestItemId === item.id).at(-1) ?? null;
    }

    isReviewable(item: IUsageRequestItem) {
        return (
            this.canReview &&
            this.isOpen &&
            this.request?.kind !== REQUEST_KIND.INFO &&
            !item.approvedDate &&
            item.batchNo === null &&
            ([REQUEST_ITEM_STATUS.WAITING, REQUEST_ITEM_STATUS.AGREED, REQUEST_ITEM_STATUS.REJECTED] as number[]).includes(item.status)
        );
    }

    draft(item: IUsageRequestItem) {
        return this.drafts.get(item.id)!;
    }

    saveReview() {
        const items = this.items
            .filter((item) => this.isDraftChanged(item))
            .map((item) => {
                const draft = this.draft(item);
                return { itemId: item.id, agree: draft.agree!, opinion: draft.opinion.trim() || null, rejectReason: draft.agree ? null : draft.reason.trim() || null };
            });
        if (items.some((item) => !item.agree && !item.rejectReason)) {
            this.messageWarning('Dòng từ chối phải có lý do');
            return;
        }
        this.run(this._usageRequestService.reviewItems(this.request!.id, items), 'Đã lưu ý kiến');
    }

    submitToState() {
        const count = this.stateCandidates.length;
        this.confirmAction({ header: 'Trình QLNN', message: `Trình cơ quan quản lý nhà nước về lưu trữ ${count} dòng tài liệu có điều kiện?` }, () =>
            this.run(this._usageRequestService.submitToState(this.request!.id), 'Đã trình QLNN'),
        );
    }

    submitBatch() {
        const count = this.batchCandidates.length;
        this.confirmAction({ header: `Trình duyệt đợt ${this.nextBatchNo}`, message: `Trình Lãnh đạo duyệt ${count} dòng đã có ý kiến?` }, () =>
            this.run(this._usageRequestService.submitBatch(this.request!.id), 'Đã trình Lãnh đạo'),
        );
    }

    confirmPaid() {
        this.confirmAction({ header: 'Xác nhận đã thu', message: `Ghi nhận đã thu phí của phiếu ${this.request!.code}?` }, () =>
            this.run(this._usageRequestService.confirmPaid(this.request!.id), 'Đã ghi nhận'),
        );
    }

    openBatch() {
        this.batchRows = this.items.filter((item) => item.batchNo !== null && !item.approvedDate).map((item) => ({ ...item, reject: false, reason: '' }));
        this.returnReason.reset('');
        this.batchVisible = true;
    }

    isGrantedStatus(item: IUsageRequestItem) {
        return REQUEST_ITEM_GRANTED_STATUSES.includes(item.status);
    }

    approveBatch() {
        const rejectItems = this.batchRows.filter((row) => row.reject).map((row) => ({ itemId: row.id, reason: row.reason.trim() }));
        if (rejectItems.some((row) => !row.reason)) {
            this.messageWarning('Dòng đổi sang không duyệt phải có lý do');
            return;
        }
        this.run(this._usageRequestService.approveBatch(this.request!.id, rejectItems), 'Đã duyệt đợt, độc giả đã được báo kết quả', () => (this.batchVisible = false));
    }

    returnBatch() {
        const reason = this.returnReason.value.trim();
        if (!reason) {
            this.messageWarning('Nhập lý do trả lại');
            return;
        }
        this.run(this._usageRequestService.returnBatch(this.request!.id, reason), 'Đã trả lại viên chức', () => (this.batchVisible = false));
    }

    openStateReview() {
        this.stateRows = this.atStateItems.map((item) => ({ item, agree: true, text: '' }));
        this.stateGeneral = false;
        this.stateGeneralAgree = true;
        this.stateGeneralOpinion = '';
        this.stateVisible = true;
    }

    sendStateReview() {
        const general = this.stateGeneral;
        if (general ? !this.stateGeneralAgree && !this.stateGeneralOpinion.trim() : this.stateRows.some((row) => !row.agree && !row.text.trim())) {
            this.messageWarning('Không đồng ý phải có ý kiến');
            return;
        }
        const body = general
            ? { items: [], generalAgree: this.stateGeneralAgree, generalOpinion: this.stateGeneralOpinion.trim() || null }
            : { items: this.stateRows.map((row) => ({ itemId: row.item.id, agree: row.agree, opinion: row.text.trim() || null })), generalAgree: null, generalOpinion: null };
        this.run(this._usageRequestService.stateReview(this.request!.id, body), 'Đã gửi ý kiến', () => (this.stateVisible = false));
    }

    issueCopies() {
        this.runTask(this._usageCopyService.issueCopies(this.request!.id, this.issueItems.map((item) => item.id)), 'Đang tạo bản sao');
    }

    buildDip() {
        this.runTask(this._usageCopyService.buildDip(this.request!.id, this.dipItems.map((item) => item.id)), 'Đang tạo tệp xác thực của gói DIP');
    }

    reissueCopies() {
        const copies = this.signableCopies;
        this.confirmAction(
            { header: 'Cấp lại bản chờ ký', message: `Tạo lại tệp của ${copies.length} bản chờ ký? Số xác thực giữ nguyên, lô ký cũ không dùng được nữa.` },
            () => this.runTask(this._usageCopyService.reissueCopies(this.request!.id, copies.map((copy) => copy.id)), 'Đang tạo lại bản chờ ký'),
        );
    }

    packageDip() {
        this.runTask(this._usageCopyService.packageDip(this.packageCopies.map((copy) => copy.id)), 'Đang đóng gói DIP');
    }

    openPaper() {
        this.paperNote.reset('');
        this.paperVisible = true;
    }

    markPaper() {
        this.run(
            this._usageCopyService.markPaperIssued(this.request!.id, this.paperItems.map((item) => item.id), this.paperNote.value.trim() || null),
            'Đã ghi cấp bản giấy',
            () => (this.paperVisible = false),
        );
    }

    // Bản sao có xác thực / tệp xác thực DIP ký bằng mẫu chữ ký có chữ "BẢN SAO" (TT05 Đ41.2)
    signCopies() {
        this.pickTemplate(`Ký ${this.signableCopies.length} bản bằng mẫu chữ ký thể hiện chữ "BẢN SAO".`, (templateId) =>
            this.openSigning(this._usageCopyService.createSigningBatch(this.signableCopies.map((copy) => copy.id), templateId)),
            TEMPLATE_KIND.COPY,
        );
    }

    reviewInfo(agree: boolean) {
        const reason = this.infoReason.value.trim();
        if (!agree && !reason) {
            this.messageWarning('Nhập lý do từ chối');
            return;
        }
        this.saving = true;
        this._usageInfoService
            .review(this.request!.id, agree, agree ? null : reason)
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) {
                    this.messageSuccess(res.data.stateSubmittedCount ? `Đã trình QLNN ${res.data.stateSubmittedCount} hồ sơ có điều kiện` : agree ? 'Đã tiếp nhận' : 'Đã từ chối');
                    this.infoRejectVisible = false;
                }
                this.reload();
            });
    }

    acceptInfo() {
        this.confirmAction({ header: 'Tiếp nhận phiếu', message: 'Tiếp nhận phiếu cung cấp thông tin? Hồ sơ có điều kiện sẽ được trình QLNN trước.' }, () => this.reviewInfo(true));
    }

    openInfoReject() {
        this.infoReason.reset('');
        this.infoRejectVisible = true;
    }

    onResultFileSelected(event: Event) {
        const input = event.target as HTMLInputElement;
        const file = input.files?.[0] ?? null;
        input.value = '';
        if (file && file.size > INFO_RESULT_MAX_BYTES) {
            this.messageWarning('Tệp quá 50 MB');
            return;
        }
        this.resultFile = file;
    }

    onResultExtrasSelected(event: Event) {
        const input = event.target as HTMLInputElement;
        const files = Array.from(input.files ?? []);
        input.value = '';
        if (files.some((file) => file.size > INFO_RESULT_MAX_BYTES)) {
            this.messageWarning('Tệp quá 50 MB');
            return;
        }
        const keptCount = (this.request?.resultExtras.length ?? 0) - this.removedExtraKeys.length;
        if (keptCount + this.resultExtras.length + files.length > INFO_RESULT_EXTRAS_LIMIT) {
            this.messageWarning(`Tối đa ${INFO_RESULT_EXTRAS_LIMIT} tệp kèm`);
            return;
        }
        this.resultExtras = [...this.resultExtras, ...files];
    }

    removeNewExtra(file: File) {
        this.resultExtras = this.resultExtras.filter((item) => item !== file);
    }

    toggleRemoveExtra(extra: IUsageInfoExtraFile) {
        this.removedExtraKeys = this.removedExtraKeys.includes(extra.objectKey)
            ? this.removedExtraKeys.filter((key) => key !== extra.objectKey)
            : [...this.removedExtraKeys, extra.objectKey];
    }

    get resultDirty() {
        return !!this.resultFile || this.resultExtras.length > 0 || this.removedExtraKeys.length > 0 || this.resultNote.value.trim() !== (this.request?.resultNote ?? '');
    }

    saveResult() {
        this.run(
            this._usageInfoService.uploadResult(this.request!.id, this.resultFile, this.resultExtras, this.removedExtraKeys, this.resultNote.value.trim() || null),
            'Đã lưu kết quả',
        );
    }

    submitResult() {
        this.confirmAction({ header: 'Trình phê duyệt kết quả', message: 'Trình Lãnh đạo phê duyệt kết quả cung cấp thông tin?' }, () =>
            this.run(this._usageInfoService.submitResult(this.request!.id), 'Đã trình phê duyệt'),
        );
    }

    openResultFile(objectKey?: string) {
        this._usageInfoService
            .findResultFileUrl(this.request!.id, objectKey)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) window.open(res.data, '_blank', 'noopener');
            });
    }

    openInfoReturn() {
        this.infoReason.reset('');
        this.infoReturnVisible = true;
    }

    returnResult() {
        const reason = this.infoReason.value.trim();
        if (!reason) {
            this.messageWarning('Nhập lý do trả lại');
            return;
        }
        this.run(this._usageInfoService.returnResult(this.request!.id, reason), 'Đã trả lại viên chức', () => (this.infoReturnVisible = false));
    }

    // Trích xuất / tổng hợp phải xác thực bằng chữ ký số (TT05 Đ44.2b, 44.3a): duyệt xong mở lô ký
    approveResult() {
        const request = this.request!;
        if (!request.requiresSigning) {
            this.confirmAction({ header: 'Duyệt kết quả', message: 'Duyệt và trả kết quả cho độc giả?' }, () =>
                this.run(this._usageInfoService.approveResult(request.id, null), 'Đã duyệt kết quả'),
            );
            return;
        }
        this.pickTemplate('Duyệt kết quả và ký số tệp PDF kết quả.', (templateId) =>
            this.openSigning(this._usageInfoService.approveResult(request.id, templateId), 'Đã duyệt, mở lô ký'),
        );
    }

    resignResult() {
        this.pickTemplate('Tạo lại lô ký tệp PDF kết quả đã duyệt.', (templateId) =>
            this.openSigning(this._usageInfoService.createSigningBatch(this.request!.id, templateId)),
        );
    }

    openSigningBatch(batchId: number) {
        this.router.navigate([SIGNING_BATCH_URL], { queryParams: { [SIGNING_BATCH_ID_PARAM]: batchId } });
    }

    deliverPaper() {
        this.confirmAction({ header: 'Đã trả bản giấy', message: 'Ghi nhận đã trả kết quả bản giấy cho độc giả và đóng phiếu?' }, () =>
            this.run(this._usageInfoService.deliverPaper(this.request!.id), 'Đã ghi nhận'),
        );
    }

    reload() {
        if (this.request) this.load(this.request.id);
    }

    private isDraftChanged(item: IUsageRequestItem) {
        const draft = this.drafts.get(item.id);
        if (!draft || draft.agree === null || !this.isReviewable(item)) return false;
        const initial = this.initialDraft(item);
        return draft.agree !== initial.agree || draft.opinion.trim() !== initial.opinion || (!draft.agree && draft.reason.trim() !== initial.reason);
    }

    private initialDraft(item: IUsageRequestItem): IReviewDraft {
        const agree =
            item.status === REQUEST_ITEM_STATUS.AGREED || (item.status === REQUEST_ITEM_STATUS.WAITING && !!item.reviewedDate)
                ? true
                : item.status === REQUEST_ITEM_STATUS.REJECTED
                  ? false
                  : null;
        return { agree, opinion: item.reviewOpinion ?? '', reason: item.rejectReason ?? '' };
    }

    private pickTemplate(message: string, accept: (templateId: number) => void, kind?: number) {
        this._dialogService
            .open(UsageTemplateDialogComponent, { header: 'Chọn mẫu chữ ký', modal: true, closable: true, width: '32rem', data: { message, kind } })
            ?.onClose.pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((templateId: number | undefined) => {
                if (templateId) accept(templateId);
            });
    }

    private openSigning(request: Observable<IBaseResponseWithData<{ signingBatchId: number | null }>>, successMessage = 'Đã tạo lô ký') {
        this.saving = true;
        request
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, successMessage) && res.data.signingBatchId) {
                    this.openSigningBatch(res.data.signingBatchId);
                    return;
                }
                this.reload();
            });
    }

    private run(request: Observable<IBaseResponse>, successMessage: string, close?: () => void) {
        this.saving = true;
        request
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, successMessage)) close?.();
                this.reload();
            });
    }

    // Tạo tệp bản cấp chạy ở tác vụ nền: xong (SignalR; mất kết nối thì hỏi lại định kỳ) thì nạp lại bản cấp
    private runTask(request: Observable<IBaseResponseWithData<IUsageCopyTaskResult>>, startMessage: string) {
        this.issuing = true;
        request
            .pipe(
                finalize(() => (this.issuing = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, startMessage)) this.watchTask(res.data.backgroundTaskId);
                this.loadCopies();
            });
    }

    private watchTask(taskId: number) {
        this._taskSubscription?.unsubscribe();
        const pushed$ = this._realtimeService.on<IBackgroundTaskUpdatedEvent>(REALTIME_EVENT.BACKGROUND_TASK_UPDATED).pipe(filter((event) => event.id === taskId));
        const polled$ = pollWhileDisconnected(this._realtimeStatus$).pipe(switchMap(() => this._backgroundTaskService.findById(taskId)));
        this._taskSubscription = merge(pushed$, polled$)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((value) => {
                const task = 'data' in value ? (this.isResponseSucceed(value, false) ? value.data : null) : value;
                if (!task || (task.status !== BACKGROUND_TASK_STATUS.SUCCEEDED && task.status !== BACKGROUND_TASK_STATUS.FAILED)) return;
                this._taskSubscription?.unsubscribe();
                if (task.status === BACKGROUND_TASK_STATUS.FAILED) this.messageError('Tạo bản cấp không thành công, xem chi tiết ở Tiến độ xử lý');
                this.loadCopies();
            });
    }

    private load(id: number) {
        this.loading = true;
        this._usageRequestService
            .findById(id)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) {
                    this.notFound = true;
                    return;
                }
                const request = res.data;
                this.request = request;
                this.statusBadge = findBadge(REQUEST_STATUSES, request.status);
                this.breadcrumbs = [{ label: 'Khai thác' }, { label: 'Phiếu yêu cầu', routerLink: USAGE_REQUEST_URL }, { label: request.code }];
                this.drafts = new Map(request.items.map((item) => [item.id, this.initialDraft(item)]));
                this.resultFile = null;
                this.resultExtras = [];
                this.removedExtraKeys = [];
                this.resultNote.reset(request.resultNote ?? '');
                this.loadCopies();
            });
    }

    private loadCopies() {
        // Cơ quan quản lý nhà nước chỉ cho ý kiến, không xem bản cấp
        if (!this.request || !(this.canReview || this.canApprove || this.canIssue || this.canApproveInfo)) return;
        this._usageCopyService
            .findByRequest(this.request.id)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res, false)) this.copies = res.data;
            });
    }
}
