import { formatDate } from '@angular/common';
import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, Validators } from '@angular/forms';
import { BaseComponent, PageHeader, SharedImports, StatusBadge } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { DialogModule } from 'primeng/dialog';
import { TextareaModule } from 'primeng/textarea';
import { IArchiveDuplicate, IArchiveDuplicateDocument, IArchiveDuplicateSide } from '@/models/archive-dossier.model';
import { ArchiveDossierService } from '@/services/archive-dossier.service';
import { SubmissionReceiveService } from '@/services/submission-receive.service';
import { SharedService } from '@/services/shared.service';
import {
    ARCHIVE_DECISION_NOTE_MAX_LENGTH,
    ARCHIVE_DOSSIER_STATUS,
    ARCHIVE_DOSSIER_STATUSES,
    ARCHIVE_DATA_LABEL,
    ARCHIVE_DOSSIER_URL,
    FONDS_URL,
    DUPLICATE_COMPARE_RESULTS,
    DUPLICATE_DECISION,
    DUPLICATE_DECISIONS,
    findBadge,
    RECORD_STATUS_NAMES,
} from '@/shared/constants/archive.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { PUBLISH_LEVEL, PUBLISH_LEVELS } from '@/shared/constants/usage.constants';

// Ô của văn bản bản mới đem so với văn bản cùng số thứ tự trong kho
type DuplicateCell = 'docIdSuffix' | 'subject' | 'issuedDate' | 'numberOfPage' | 'sha256';

// So trùng: kết quả so tệp + RECORDSTATUS gói khai, mục lục hồ sơ đang lưu và hồ sơ mới cạnh nhau (ô khác tô màu);
// ba lựa chọn Không tiếp nhận / Tiếp nhận thay thế / Tiếp nhận thêm phụ tố, lựa chọn gợi ý có nhãn, lý do nhập trong hộp
@Component({
    selector: 'app-dossier-duplicate',
    imports: [SharedImports, PageHeader, StatusBadge, TextareaModule, DialogModule],
    templateUrl: './dossier-duplicate.component.html',
})
export class DossierDuplicateComponent extends BaseComponent {
    private readonly _archiveDossierService = inject(ArchiveDossierService);
    private readonly _receiveService = inject(SubmissionReceiveService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);

    private readonly _canDecideImport = this._sharedService.isGranted(PermissionConstants.FUNCTION_ARCHIVE_DUPLICATE);
    private readonly _canDecideSubmission = this._sharedService.isGranted(PermissionConstants.FUNCTION_SUBMISSION_RECEIVE);
    // Mở từ màn Tiếp nhận: quay về đó sau khi quyết
    private readonly _returnUrl = this.safeReturnUrl(this._activatedRoute.snapshot.queryParamMap.get('returnUrl'));
    readonly reasonMaxLength = ARCHIVE_DECISION_NOTE_MAX_LENGTH;
    readonly decisions = DUPLICATE_DECISIONS;
    readonly decisionValue = DUPLICATE_DECISION;
    // Ô bản mới khác bản trong kho
    readonly diffClass = 'rounded bg-[var(--app-green-soft)] px-1.5 py-px text-[var(--app-green)]';

    dossierId = 0;
    duplicate: IArchiveDuplicate | null = null;
    breadcrumbs: MenuItem[] = [{ label: 'Tài liệu lưu trữ' }, { label: ARCHIVE_DATA_LABEL, routerLink: FONDS_URL }, { label: 'Chờ xử lý trùng' }];
    reason = new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(ARCHIVE_DECISION_NOTE_MAX_LENGTH)] });
    deciding = false;
    // Lựa chọn đang mở hộp lý do; null là hộp đóng
    pendingDecision: number | null = null;
    // Văn bản trong kho theo số thứ tự, để tô ô khác ở bản mới
    private _oldBySuffix = new Map<string, IArchiveDuplicateDocument>();

    override ngOnInit(): void {
        this._activatedRoute.paramMap.pipe(takeUntilDestroyed(this._destroyRef)).subscribe((params) => {
            this.dossierId = Number(params.get('id'));
            this.load();
        });
    }

    get isPending() {
        return this.duplicate?.undecided ?? false;
    }

    // Hồ sơ thu nộp Chờ duyệt: quyết bằng quyền Tiếp nhận, chỉ ghi lựa chọn, áp khi phê duyệt
    get isSubmission() {
        return this.duplicate?.new.status === ARCHIVE_DOSSIER_STATUS.PENDING_APPROVAL;
    }

    get canDecide() {
        return this.isSubmission ? this._canDecideSubmission : this._canDecideImport;
    }

    get statusBadge() {
        return this.isSubmission ? { label: this.duplicate!.new.statusName, tone: 'blue' as const } : findBadge(ARCHIVE_DOSSIER_STATUSES, this.duplicate!.new.status);
    }

    get hasReason() {
        return this.reason.valid && this.reason.value.trim().length > 0;
    }

    get compareBadge() {
        return findBadge(DUPLICATE_COMPARE_RESULTS, this.duplicate!.compareResult ?? 0);
    }

    // "136 / 138 văn bản trùng SHA-256": số văn bản bản mới cùng tệp với văn bản cùng số thứ tự trong kho
    get matchedText() {
        const documents = this.duplicate!.new.documents;
        const matched = documents.filter((document) => !this.isDifferentCell(document, 'sha256')).length;
        return `${matched} / ${documents.length} văn bản trùng SHA-256`;
    }

    get recordStatusText() {
        const status = this.duplicate!.recordStatus;
        return `${status} · ${RECORD_STATUS_NAMES[status] ?? status}`;
    }

    get suggestedLabel() {
        return this.decisionLabel(this.duplicate?.suggestedDecision ?? null);
    }

    get dialogVisible() {
        return this.pendingDecision !== null;
    }

    set dialogVisible(visible: boolean) {
        if (!visible) this.pendingDecision = null;
    }

    decisionLabel(decision: number | null) {
        return this.decisions.find((item) => item.value === decision)?.label ?? '';
    }

    // Hồ sơ cũ còn Đang lưu: không còn thì quyết không đổi gì hồ sơ cũ, Thay thế để hồ sơ mới ở Chưa phân loại
    get oldActive() {
        return this.duplicate?.old?.status === ARCHIVE_DOSSIER_STATUS.ACTIVE;
    }

    // Câu hệ quả trong hộp lý do của từng lựa chọn
    get consequence() {
        const old = this.duplicate?.old;
        const oldActive = this.oldActive;
        if (this.isSubmission) {
            return this.pendingDecision === DUPLICATE_DECISION.REJECT
                ? 'Hồ sơ tính Không đạt trong báo cáo xử lý nghiệp vụ, không cần đánh giá văn bản; lựa chọn áp khi phê duyệt.'
                : `Lựa chọn được ghi lại và áp khi phê duyệt.${oldActive ? ` Tới lúc đó hồ sơ cũ ${old!.fileCode} giữ nguyên Đang lưu.` : ''}`;
        }
        switch (this.pendingDecision) {
            case DUPLICATE_DECISION.REJECT:
                return `Hồ sơ mới bị bỏ, xoá tệp đã tách; lý do ghi vào kết quả lần nộp.${oldActive ? ' Hồ sơ cũ giữ nguyên Đang lưu.' : ''}`;
            case DUPLICATE_DECISION.REPLACE:
                return oldActive
                    ? `Hồ sơ mới vào kho, nằm đúng nhóm phân loại của hồ sơ cũ và được dựng AIP. Hồ sơ cũ ${old!.fileCode} chuyển sang Xem xét hủy.`
                    : 'Hồ sơ mới vào kho ở nhóm Chưa phân loại và được dựng AIP. Không còn hồ sơ Đang lưu cùng mã để chuyển Xem xét hủy.';
            default:
                return '';
        }
    }

    // "H49.64.33.2001.160.1.01" từ mã phụ tố và đuôi mã văn bản đầu, như BE đổi khi thêm phụ tố (đuôi gốc ".01", không phải số thứ tự)
    get suffixDocIdSample() {
        const first = this.duplicate?.new.documents[0];
        return first && this.duplicate?.suffixFileCode ? `${this.duplicate.suffixFileCode}${first.docId.slice(first.docId.lastIndexOf('.'))}` : '';
    }

    // Ô bản mới khác bản trong kho: văn bản cùng số thứ tự không có hoặc giá trị khác
    isDifferentCell(document: IArchiveDuplicateDocument, cell: DuplicateCell) {
        if (!this.duplicate?.old) return false;
        const old = this._oldBySuffix.get(document.docIdSuffix);
        if (!old) return true;
        return cell === 'sha256' ? !document.isSameFile : (old[cell] ?? '') !== (document[cell] ?? '');
    }

    // "4f1c…a90e"
    shortSha(sha: string) {
        return sha.length > 8 ? `${sha.slice(0, 4).toLowerCase()}…${sha.slice(-4).toLowerCase()}` : sha.toLowerCase();
    }

    // "lần nộp 01 · 15/12/2026 · 137 văn bản · 233 trang"
    sideInfo(side: IArchiveDuplicateSide) {
        const parts = [side.accessionNo ? `lần nộp ${String(side.accessionNo).padStart(2, '0')}` : 'chưa cấp số lần nộp'];
        if (side.accessionDate) parts.push(formatDate(side.accessionDate, 'dd/MM/yyyy', 'en-US'));
        parts.push(`${side.documentCount} văn bản`, `${side.totalPage} trang`);
        return parts.join(' · ');
    }

    // Mở hộp lý do của một lựa chọn, lý do nhập lại từ đầu
    openDecision(decision: number) {
        this.reason.reset();
        this.pendingDecision = decision;
    }

    back() {
        this.router.navigateByUrl(this._returnUrl ?? ARCHIVE_DOSSIER_URL);
    }

    // Chỉ nhận đường dẫn trong app kho, tránh chuyển ra trang ngoài
    private safeReturnUrl(url: string | null) {
        return url && url.startsWith('/kho/') ? url : null;
    }

    private load() {
        this.loading = true;
        this._archiveDossierService
            .findDuplicate(this.dossierId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe({
                next: (res) => {
                    this.loading = false;
                    if (!this.isResponseSucceed(res)) return;
                    this.duplicate = res.data;
                    if (this.isSubmission && this._returnUrl) {
                        this.breadcrumbs = [{ label: 'Thu nộp' }, { label: 'Tiếp nhận', routerLink: this._returnUrl }, { label: 'So trùng hồ sơ' }];
                    }
                    this._oldBySuffix = new Map((res.data.old?.documents ?? []).map((document) => [document.docIdSuffix, document]));
                },
                error: () => (this.loading = false),
            });
    }

    // Tiếp nhận thay thế một hồ sơ đang công bố: hồ sơ mới vào kho ở mức Ẩn nên độc giả tạm không thấy
    get republishLevel() {
        const level = this.duplicate?.old?.publishLevel ?? PUBLISH_LEVEL.HIDDEN;
        return this.pendingDecision === DUPLICATE_DECISION.REPLACE && level > PUBLISH_LEVEL.HIDDEN ? PUBLISH_LEVELS.find((item) => item.value === level)?.label : null;
    }

    // Quyết xong quay về danh sách
    decide() {
        const decision = this.pendingDecision;
        if (decision === null) return;
        if (!this.hasReason) {
            this.reason.markAsTouched();
            return;
        }
        this.deciding = true;
        const body = { decision, reason: this.reason.value.trim() };
        const label = this.decisionLabel(decision).toLowerCase();
        const message = this.isSubmission
            ? `Đã ghi lựa chọn ${label}, áp khi phê duyệt`
            : `Đã ${label}${this.republishLevel ? '. Hồ sơ mới đang Ẩn, cần đề xuất công bố lại' : ''}`;
        (this.isSubmission ? this._receiveService.decideDuplicate(this.dossierId, body) : this._archiveDossierService.decideDuplicate(this.dossierId, body))
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe({
                next: (res) => {
                    this.deciding = false;
                    if (this.isResponseSucceed(res, true, message)) {
                        this.pendingDecision = null;
                        this.back();
                    }
                },
                error: () => (this.deciding = false),
            });
    }
}
