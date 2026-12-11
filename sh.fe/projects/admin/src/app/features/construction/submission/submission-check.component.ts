import { Location } from '@angular/common';
import { afterNextRender, Component, DestroyRef, ElementRef, inject, Injector, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup } from '@angular/forms';
import { AutoCompleteCompleteEvent, AutoCompleteModule } from 'primeng/autocomplete';
import { SplitterModule, SplitterResizeEndEvent } from 'primeng/splitter';
import { TagModule } from 'primeng/tag';
import { combineLatest, distinctUntilChanged, finalize, map, startWith, Subject, switchMap } from 'rxjs';
import { PairImportStore } from '@/core/realtime/pair-import.store';
import { IViewProject } from '@/models/project.model';
import { ICheckSubmission, IFindSubmissionDetail, ISubmissionDetail, ISubmissionField, ISubmissionFilter } from '@/models/submission.model';
import { ProjectService } from '@/services/project.service';
import { SharedService } from '@/services/shared.service';
import { SubmissionService } from '@/services/submission.service';
import { BaseComponent } from '@/shared/base/base.component';
import { PairImportBannerComponent } from '@/shared/components/pair-import-banner/pair-import-banner.component';
import { DOCUMENT_ENUM_OUT_OF_TEXT } from '@/shared/constants/document-field.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { PROJECT_STATUS, PROJECT_URL } from '@/shared/constants/project.constants';
import {
    ENTRY_RETURN_LIMIT,
    SUBMISSION_CHECK_STATUS,
    SUBMISSION_CHECK_STATUSES,
    SUBMISSION_ERROR_CODE,
    SUBMISSION_QA_STATUS,
    SUBMISSION_QA_STATUSES,
    SUBMISSION_ROLE,
    SUBMISSION_ROLE_BY_VIEWER_ROLE,
    SubmissionRole,
} from '@/shared/constants/submission.constants';
import { SharedImports } from '@/shared/import.shared';
import { IBaseResponse } from '@/shared/models/request-paging.base.models';
import { isOutOfEnum } from '@/shared/utils/enum-value';
import { IFieldMergeConflict, isFieldDataChanged, mergeSubmissionFields } from './submission-fields';
import { openSubmissionHistory } from './submission-history-dialog/submission-history-dialog.component';
import { SubmissionPdfCacheService } from './submission-pdf-viewer/submission-pdf-cache.service';
import { SubmissionJumpComponent } from './submission-jump/submission-jump.component';
import { SubmissionMergeDialogComponent } from './submission-merge-dialog/submission-merge-dialog.component';
import { SubmissionPdfViewerComponent } from './submission-pdf-viewer/submission-pdf-viewer.component';
import { FONT_SIZE_MAX, FONT_SIZE_MIN, ISubmissionLayout, readSubmissionLayout, writeSubmissionLayout } from './submission-layout';
import { AdjacentDirection, DOCUMENT_TYPE_NAME_PARAM, isFilterEdge, readSubmissionQuery, SubmissionQuery } from './submission-query';
import { buildLocationText } from './submission-location';

const FIELD_ELEMENT_ID_PREFIX = 'submission-field-';
// Lưu bị chặn vì văn bản / dự án vừa đổi trạng thái: tải lại để form chuyển chỉ đọc (43.18)
const RELOAD_AFTER_SAVE_CODES: number[] = [
    SUBMISSION_ERROR_CODE.QA_PASSED_LOCKED,
    SUBMISSION_ERROR_CODE.PROJECT_DONE,
    SUBMISSION_ERROR_CODE.PROJECT_EXPIRED,
];

// Lý do chỉ đọc (thiếu quyền / dự án đã xong, hết hạn / Data mở văn bản đã QA đạt) — 43.9; hiện ở dòng tóm tắt tiêu đề form (53.8)
interface IReadonlyBanner {
    message: string;
}

type WrongFieldTone = 'red' | 'amber';

// Dòng tóm tắt bên phải tiêu đề form (53.8)
interface IFormSummary {
    tone: 'gray' | WrongFieldTone;
    text: string;
    isLocked?: boolean;
}

// Chú thích 1 dòng dưới trường QA đánh sai (53.11)
interface IWrongFieldNote {
    tone: WrongFieldTone;
    text: string;
}

// Màn Nhập liệu: kiểm tra một văn bản (Task 43)
@Component({
    selector: 'app-submission-check',
    imports: [SharedImports, AutoCompleteModule, SplitterModule, TagModule, SubmissionPdfViewerComponent, PairImportBannerComponent, SubmissionMergeDialogComponent, SubmissionJumpComponent],
    templateUrl: './submission-check.component.html',
    // Phím tắt nghe ở document để vẫn chạy khi focus rơi về body (sau khi đóng hộp hỏi); đóng tab / F5 khi có sửa thì trình duyệt hỏi (43.12)
    host: { '(document:keydown)': 'onKeydown($event)', '(window:beforeunload)': 'onBeforeUnload($event)' },
    providers: [SubmissionPdfCacheService],
})
export class SubmissionCheckComponent extends BaseComponent {
    private readonly _projectService = inject(ProjectService);
    private readonly _submissionService = inject(SubmissionService);
    private readonly _sharedService = inject(SharedService);
    private readonly _pairImportStore = inject(PairImportStore);
    private readonly _location = inject(Location);
    private readonly _element = inject(ElementRef<HTMLElement>).nativeElement;
    private readonly _injector = inject(Injector);
    private readonly _destroyRef = inject(DestroyRef);
    private readonly _jump = viewChild(SubmissionJumpComponent);
    private _jumpFilter?: { query: SubmissionQuery; filter: ISubmissionFilter };

    private readonly _projectId = Number(this._activatedRoute.snapshot.paramMap.get('id'));
    private readonly _documentTypeId = Number(this._activatedRoute.snapshot.paramMap.get('documentTypeId'));
    // Tên metadata màn danh sách gửi kèm; mở link trực tiếp thì rỗng
    private readonly _documentTypeName = this._activatedRoute.snapshot.queryParamMap.get(DOCUMENT_TYPE_NAME_PARAM) ?? '';
    // Mở từ màn danh sách trong phiên này thì nút ← quay lại đúng tab, lọc, trang (43.13)
    private readonly _fromList = !!(this._location.getState() as { fromList?: boolean } | null)?.fromList;
    private readonly _reload$ = new Subject<void>();
    // Đã hỏi rời văn bản (hoặc vừa lưu xong) thì điều hướng của màn đi qua guard không hỏi lại
    private _allowLeave = false;

    project?: IViewProject;
    role: SubmissionRole | null = null;
    submission?: ISubmissionDetail;
    query: SubmissionQuery = readSubmissionQuery(this._activatedRoute.snapshot.queryParamMap);
    // GET {id} trả 820: văn bản không được giao cho người xem (43.17)
    isNotAssigned = false;
    // Trường hiện trong form: isShowListView, cộng trường QA đánh sai dù ẩn (43.7)
    visibleFields: ISubmissionField[] = [];
    // Gợi ý đang hiện của từng trường kiểu danh mục, theo Id trường
    suggestions: Record<number, string[]> = {};
    readonly isOutOfEnum = isOutOfEnum;
    readonly outOfEnumText = DOCUMENT_ENUM_OUT_OF_TEXT;
    // Trường QA đánh sai còn trong cấu hình (43.15)
    wrongFieldIds = new Set<number>();
    readonlyBanner: IReadonlyBanner | null = null;
    // Cặp đang import nền: khoá Lưu, ô vẫn gõ được
    isPairImporting = false;
    readonly pairImportNote = 'Tạm thời chưa lưu được văn bản, bạn vẫn xem và gõ được.';
    override form = new FormGroup<Record<string, FormControl<string>>>({});
    saving = false;
    // Đang tải bản mới nhất sau khi lưu bị chặn vì người khác vừa sửa
    resolvingConflict = false;
    navigating = false;
    // Ô lấy bản người khác khi tự gộp: viền xanh + dòng phụ tới khi đổi văn bản
    autoMergedFieldIds = new Set<number>();
    // Hộp chọn từng ô khi hai bên cùng sửa một ô
    mergeConflicts: IFieldMergeConflict[] = [];
    mergeAutoMergedNames: string[] = [];
    mergeVisible = false;
    // Hướng không còn văn bản thì tắt nút, mở văn bản khác thì bật lại
    noMore: Record<AdjacentDirection, boolean> = { previous: false, next: false };
    layout = readSubmissionLayout();
    resizing = false;
    readonly fontSizeMin = FONT_SIZE_MIN;
    readonly fontSizeMax = FONT_SIZE_MAX;
    readonly entryReturnLimit = ENTRY_RETURN_LIMIT;

    get checkStatus() {
        return SUBMISSION_CHECK_STATUSES.find((status) => status.value === this.submission?.statusCheck);
    }

    get qaStatus() {
        return SUBMISSION_QA_STATUSES.find((status) => status.value === this.submission?.statusQa);
    }

    // "Hồ sơ … · Hộp … · <metadata>", bỏ vế rỗng; dữ liệu đã có tiền tố thì không lặp
    get locationText() {
        return buildLocationText(this.submission?.profileRange, this.submission?.box, this._documentTypeName);
    }

    // position = null: văn bản không thuộc bộ lọc đang chọn (vd. mở qua "Tiếp tục")
    get isOutsideFilter() {
        return this.submission?.position == null;
    }

    // Văn bản bị QA trả lại và form sửa được (chỉ đọc thắng QA trả lại): đổi nhãn Lưu, tóm tắt số trường sai còn lại
    get isReturned() {
        return !this.readonlyBanner && this.submission?.statusCheck === SUBMISSION_CHECK_STATUS.RETURNED;
    }

    // Người nhập đang sửa văn bản bị trả: số lần bị trả với mình (0 = không hiện)
    get returnCount() {
        return this.role === SUBMISSION_ROLE.DATA && this.isReturned ? (this.submission?.returnCount ?? 0) : 0;
    }

    // Còn 1 lần trả nữa là văn bản về pool
    get isLastReturn() {
        return this.returnCount === ENTRY_RETURN_LIMIT - 1;
    }

    get wrongFields() {
        return this.visibleFields.filter((field) => this.wrongFieldIds.has(field.documentFieldId));
    }

    // Chỉ đọc → lý do khoá; đang bị trả → số trường sai chưa sửa / đã sửa hết; còn lại → số trường (53.8)
    get formSummary(): IFormSummary {
        if (this.readonlyBanner) return { tone: 'gray', text: this.readonlyBanner.message, isLocked: true };
        if (this.isReturned) {
            const remaining = this.wrongFields.filter((field) => !this.isEdited(field)).length;
            return remaining
                ? { tone: 'red', text: `Còn ${remaining} / ${this.wrongFields.length} trường QA đánh sai` }
                : { tone: 'amber', text: 'Đã sửa hết trường sai — Lưu để gửi QA lại' };
        }
        const fieldCount = `${this.visibleFields.length} trường`;
        return { tone: 'gray', text: this.keepsQaPassed ? `${fieldCount} · Dự án đang nghiệm thu: sửa không làm mất kết quả QA đạt` : fieldCount };
    }

    get isBusy() {
        return this.loading || this.saving || this.resolvingConflict || this.navigating;
    }

    // Văn bản đầu / cuối bộ lọc thì tắt sẵn nút chiều đó; văn bản ngoài bộ lọc chỉ tắt sau khi BE báo hết (317)
    isEdge(direction: AdjacentDirection) {
        return this.noMore[direction] || isFilterEdge(this.submission, direction);
    }

    override ngOnInit(): void {
        this._projectService
            .findById(this._projectId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res, false)) return this.handleProjectError(res);
                this.project = res.data;
                const viewerRole = res.data.viewerRoles.find((item) => item.documentTypeId === this._documentTypeId);
                this.role = viewerRole ? SUBMISSION_ROLE_BY_VIEWER_ROLE[viewerRole.viewerRole] ?? null : null;
                if (this.role === SUBMISSION_ROLE.QA) {
                    this.messageInfo('Màn Nhập liệu không dành cho QA');
                    this.navigateToList();
                    return;
                }
                this.watchSubmission();
                this.watchPairImport();
            });
    }

    // Có sửa chưa lưu thì hỏi trước khi rời màn (43.12)
    canDeactivate(): boolean | Promise<boolean> {
        return this._allowLeave || !this.hasChanges() ? true : this.confirmLeave();
    }

    // Ctrl + Enter lưu, Ctrl + ↑ / ↓ sang văn bản trước / sau, Ctrl + G mở / đóng ô đi tới văn bản (chặn "Tìm tiếp" của trình duyệt);
    // phím gõ trong dialog (hỏi, Lịch sử) thì bỏ qua, trong popover đi tới chỉ nhận Ctrl + G
    onKeydown(event: KeyboardEvent) {
        const target = event.target as HTMLElement;
        if (!event.ctrlKey || target.closest('.p-dialog')) return;
        if (event.key.toLowerCase() === 'g') {
            event.preventDefault();
            this._jump()?.toggle();
            return;
        }
        if (target.closest('.p-popover')) return;
        if (event.key === 'Enter') {
            event.preventDefault();
            this.save();
        } else if (event.key === 'ArrowUp' || event.key === 'ArrowDown') {
            event.preventDefault();
            this.navigate(event.key === 'ArrowUp' ? 'previous' : 'next');
        }
    }

    // Ô danh mục đang mở gợi ý tự chặn lan ↑ / ↓ (PrimeNG stopPropagation) nên Ctrl + ↑ / ↓ không tới document: bắt ngay ở ô,
    // rồi dừng lan để document không chạy lần hai khi gợi ý đóng. Enter không bị chặn nên vẫn để document xử lý
    onEnumKeydown(event: KeyboardEvent) {
        if (!event.ctrlKey || (event.key !== 'ArrowUp' && event.key !== 'ArrowDown')) return;
        event.stopPropagation();
        this.onKeydown(event);
    }

    onBeforeUnload(event: BeforeUnloadEvent) {
        if (this.hasChanges()) {
            event.preventDefault();
        }
    }

    // ◀ ▶ đi trong bộ lọc (43.8); có sửa chưa lưu thì hỏi trước khi gọi BE
    async navigate(direction: AdjacentDirection) {
        if (!this.submission || this.isBusy || this.isEdge(direction)) return;
        if (this.hasChanges() && !(await this.confirmLeave())) return;
        const request =
            direction === 'next'
                ? this._submissionService.next(this.submission.id, this.buildFilter())
                : this._submissionService.previous(this.submission.id, this.buildFilter());
        this.navigating = true;
        request
            .pipe(
                finalize(() => (this.navigating = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, false)) {
                    this.openSubmission(res.data.id);
                } else if (res.code === SUBMISSION_ERROR_CODE.NO_MORE_SUBMISSION) {
                    this.noMore[direction] = true;
                } else {
                    this.handleProjectError(res);
                }
            });
    }

    // Đi tới văn bản chọn trong ô "x / N": như ◀ ▶, có sửa chưa lưu thì hỏi trước
    async jumpTo(submissionId: number) {
        if (!this.submission || this.isBusy || submissionId === this.submission.id) return;
        if (this.hasChanges() && !(await this.confirmLeave())) return;
        this.openSubmission(submissionId);
    }

    // Bộ lọc vừa đổi nên không còn văn bản thứ n: chỉ cập nhật tổng, giữ chữ đang gõ
    updateTotal(total: number) {
        if (this.submission) this.submission.totalItems = total;
    }

    // Lọc của màn danh sách mang theo, dùng cho ô đi tới văn bản; giữ cùng object tới khi query đổi để input không đổi mỗi lượt render
    get jumpFilter() {
        if (this._jumpFilter?.query !== this.query) this._jumpFilter = { query: this.query, filter: this.buildFilter() };
        return this._jumpFilter.filter;
    }

    // Dự án đang nghiệm thu: sửa văn bản đã QA đạt giữ kết quả QA đạt, không phải QA lại (74.6)
    get keepsQaPassed() {
        return this.project?.status === PROJECT_STATUS.ACCEPTING && this.submission?.statusQa === SUBMISSION_QA_STATUS.PASSED;
    }

    // Lưu = Kiểm tra (43.10); Quản lý sửa văn bản đã QA đạt thì hỏi trước vì văn bản phải QA lại, trừ khi dự án đang nghiệm thu (74.6)
    save() {
        if (!this.submission || this.readonlyBanner || this.isBusy || this.isPairImporting) return;
        if (this.submission.statusQa !== SUBMISSION_QA_STATUS.PASSED || !this.hasChanges() || this.keepsQaPassed) {
            this.submitCheck();
            return;
        }
        this._confirmationService.confirm({
            header: 'Văn bản đã QA đạt',
            message: 'Lưu thay đổi sẽ đưa văn bản về Chưa QA và phải QA lại. Tiếp tục?',
            closable: true,
            closeOnEscape: true,
            rejectButtonProps: { label: 'Huỷ', severity: 'secondary', outlined: true },
            acceptButtonProps: { label: 'Lưu và QA lại' },
            accept: () => this.submitCheck(),
        });
    }

    backToList() {
        if (this._fromList) {
            this._location.back();
        } else {
            this.navigateToList();
        }
    }

    toggleDirection() {
        this.saveLayout({ ...this.layout, direction: this.layout.direction === 'horizontal' ? 'vertical' : 'horizontal' });
    }

    changeFontSize(step: number) {
        const fontSize = Math.min(FONT_SIZE_MAX, Math.max(FONT_SIZE_MIN, this.layout.fontSize + step));
        this.saveLayout({ ...this.layout, fontSize });
    }

    openHistory() {
        openSubmissionHistory(this._dialogService, this.submission!.id, this.submission!.fileName);
    }

    fieldElementId(documentFieldId: number) {
        return FIELD_ELEMENT_ID_PREFIX + documentFieldId;
    }

    // Khác giá trị gốc sau khi trim (43.12 / 43.15)
    isEdited(field: ISubmissionField) {
        const value = this.form.controls[field.documentFieldId]?.value ?? field.data;
        return value.trim() !== field.data.trim();
    }

    // Gõ lọc gợi ý theo danh mục của trường (chứa chuỗi gõ, không phân biệt hoa thường); ô trống hiện cả danh mục
    suggest(field: ISubmissionField, event: AutoCompleteCompleteEvent) {
        const query = event.query.trim().toLowerCase();
        this.suggestions[field.documentFieldId] = field.enumValues!.filter((value) => value.toLowerCase().includes(query));
    }

    // Chú thích trường QA đánh sai khi văn bản đang bị trả, kể cả lúc chỉ đọc (khi đó không sửa được nên luôn đỏ) — 53.11
    wrongFieldNote(field: ISubmissionField): IWrongFieldNote | null {
        if (this.submission?.statusCheck !== SUBMISSION_CHECK_STATUS.RETURNED || !this.wrongFieldIds.has(field.documentFieldId)) return null;
        if (this.isEdited(field)) return { tone: 'amber', text: 'Đã sửa · sẽ gửi QA lại khi Lưu' };
        const reason = this.submission.qaReason?.trim();
        return { tone: 'red', text: reason ? `QA đánh sai — ${reason}` : 'QA đánh sai' };
    }

    // Mở văn bản: cuộn tới ô nhập rồi focus
    focusField(documentFieldId: number) {
        const input = this._element.querySelector(`#${this.fieldElementId(documentFieldId)}`) as HTMLInputElement | null;
        input?.scrollIntoView({ block: 'center' });
        input?.focus({ preventScroll: true });
    }

    onResizeEnd(event: SplitterResizeEndEvent) {
        this.resizing = false;
        this.saveLayout({ ...this.layout, sizes: [Number(event.sizes[0]), Number(event.sizes[1])] });
    }

    // :submissionId đổi khi ◀ ▶ mà component không tạo lại; _reload$ tải lại văn bản hiện tại; switchMap bỏ kết quả cũ còn đang tải
    private watchSubmission() {
        combineLatest([this._activatedRoute.paramMap, this._activatedRoute.queryParamMap, this._reload$.pipe(startWith(undefined))])
            .pipe(
                switchMap(([params, queryParams]) => {
                    this.query = readSubmissionQuery(queryParams);
                    this.loading = true;
                    return this._submissionService
                        .findById(Number(params.get('submissionId')), this.detailQuery())
                        .pipe(finalize(() => (this.loading = false)));
                }),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res, false)) return this.handleSubmissionError(res);
                this.isNotAssigned = false;
                this.applySubmission(res.data);
            });
    }

    // Cặp thôi import thì xem văn bản đang mở có bị đổi không
    private watchPairImport() {
        this._pairImportStore
            .watch(this._projectId, this._documentTypeId)
            .pipe(
                map((running) => !!running),
                distinctUntilChanged(),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((isImporting) => {
                const isFinished = this.isPairImporting && !isImporting;
                this.isPairImporting = isImporting;
                if (isFinished) this.reloadAfterImport();
            });
    }

    // Không đổi ô nào → thôi; đổi mà chưa gõ gì → nạp bản mới + toast; đã gõ chưa lưu → hỏi giữ bản đang gõ hay tải lại (thiết kế Màn 5)
    private reloadAfterImport() {
        const current = this.submission;
        if (!current) return;
        this._submissionService
            .findById(current.id, this.detailQuery())
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (current !== this.submission || !this.isResponseSucceed(res, false) || !isFieldDataChanged(current.fields, res.data.fields)) return;
                if (!this.hasChanges()) {
                    this.applySubmission(res.data);
                    this.messageInfo('Văn bản vừa được cập nhật');
                    return;
                }
                this._confirmationService.confirm({
                    header: 'Văn bản vừa được cập nhật',
                    message: `${current.fileName} bị import đổi trong lúc bạn đang mở. Tải lại để thấy dữ liệu mới. Phần bạn đang gõ chưa lưu sẽ mất.`,
                    closable: true,
                    closeOnEscape: true,
                    rejectButtonProps: { label: 'Giữ bản đang gõ', severity: 'secondary', outlined: true },
                    acceptButtonProps: { label: 'Tải lại văn bản' },
                    accept: () => this.applySubmission(res.data),
                    reject: () => this.keepTypedValues(res.data),
                });
            });
    }

    // Lấy bản server mới làm mốc so sánh, ô đã gõ giữ chữ đang gõ
    private keepTypedValues(submission: ISubmissionDetail) {
        const typedValues = this.visibleFields
            .filter((field) => this.isEdited(field))
            .map((field) => [field.documentFieldId, this.form.controls[field.documentFieldId].value] as const);
        this.applySubmission(submission);
        for (const [documentFieldId, value] of typedValues) {
            this.form.controls[documentFieldId]?.setValue(value);
        }
    }

    // Dựng lại form theo văn bản vừa tải; sửa được thì focus trường sai đầu tiên nếu đang bị trả, không thì trường đầu tiên (43.7 / 53.12)
    private applySubmission(submission: ISubmissionDetail) {
        if (submission.id !== this.submission?.id) {
            this.noMore = { previous: false, next: false };
        }
        this._allowLeave = false;
        this.submission = submission;
        this.autoMergedFieldIds = new Set();
        this.readonlyBanner = this.resolveReadonlyBanner(submission);
        const fieldIds = new Set(submission.fields.map((field) => field.documentFieldId));
        this.wrongFieldIds = new Set(submission.qaWrongDocumentFieldIds.filter((id) => fieldIds.has(id)));
        this.visibleFields = submission.fields.filter((field) => field.isShowListView || this.wrongFieldIds.has(field.documentFieldId));
        this.form = new FormGroup(
            Object.fromEntries(this.visibleFields.map((field) => [field.documentFieldId, new FormControl(field.data, { nonNullable: true })])),
        );
        if (this.readonlyBanner) {
            this.form.disable();
        } else if (this.visibleFields.length) {
            const focusedField = (this.isReturned && this.wrongFields[0]) || this.visibleFields[0];
            afterNextRender(() => this.focusField(focusedField.documentFieldId), { injector: this._injector });
        }
    }

    // Xét theo thứ tự, lấy điều kiện đầu tiên khớp (43.9); Quản lý sửa hộ được văn bản đã QA đạt
    private resolveReadonlyBanner(submission: ISubmissionDetail): IReadonlyBanner | null {
        if (!this._sharedService.isGranted(PermissionConstants.FUNCTION_SUBMISSION_CHECK)) {
            return { message: 'Bạn chỉ có quyền xem văn bản.' };
        }
        if (!this._sharedService.isSuperAdmin()) {
            if (this.project!.status === PROJECT_STATUS.DONE) return { message: 'Dự án đã xong — chỉ xem.' };
            if (this.project!.status === PROJECT_STATUS.EXPIRED) return { message: 'Dự án đã hết hạn — chỉ xem.' };
        }
        if (this.role === SUBMISSION_ROLE.DATA && submission.statusQa === SUBMISSION_QA_STATUS.PASSED) {
            return { message: 'Văn bản đã QA đạt — đã khoá, không sửa được nữa.' };
        }
        return null;
    }

    // Form chỉ đọc không bao giờ "có sửa" (43.12)
    private hasChanges() {
        return !this.readonlyBanner && this.visibleFields.some((field) => this.isEdited(field));
    }

    // Giống confirmAction nhưng trả Promise có cả nhánh ở lại (guard / ◀ ▶ cần biết người dùng chọn gì)
    private confirmLeave(): Promise<boolean> {
        return new Promise((resolve) =>
            this._confirmationService.confirm({
                message: 'Bạn có thay đổi chưa lưu. Rời văn bản này?',
                closable: true,
                closeOnEscape: true,
                rejectButtonProps: { label: 'Ở lại', severity: 'secondary', outlined: true },
                acceptButtonProps: { label: 'Rời đi', severity: 'danger' },
                accept: () => resolve(true),
                reject: () => resolve(false),
            }),
        );
    }

    // Gửi MỌI trường của văn bản: trường hiện lấy giá trị đang gõ, trường ẩn gửi giá trị gốc; không gửi note.
    // isRetry = lần lưu lại sau khi gộp: lại bị chặn thì không tự lưu nữa
    private submitCheck(isRetry = false) {
        const submission = this.submission!;
        const body: ICheckSubmission = {
            id: submission.id,
            projectId: this._projectId,
            documentTypeId: this._documentTypeId,
            datas: submission.fields.map((field) => ({
                documentFieldId: field.documentFieldId,
                data: this.form.controls[field.documentFieldId]?.value ?? field.data,
            })),
            versionDate: submission.versionDate,
        };
        this.saving = true;
        this.form.disable();
        this._submissionService
            .check(body)
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res, false)) {
                    this.form.enable();
                    return this.handleSaveError(res, isRetry);
                }
                this._messageService.add({ closable: true, severity: 'success', detail: `Đã lưu ${submission.fileName}`, life: 2000 });
                this.openNextAfterSave(submission.id);
            });
    }

    // Lưu xong sang văn bản kế trong bộ lọc; không sang được thì ở lại và tải lại để thấy trạng thái mới
    private openNextAfterSave(submissionId: number) {
        this.navigating = true;
        this._submissionService
            .next(submissionId, this.buildFilter())
            .pipe(
                finalize(() => (this.navigating = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, false)) {
                    this.openSubmission(res.data.id);
                    return;
                }
                if (res.code === SUBMISSION_ERROR_CODE.NO_MORE_SUBMISSION) {
                    this.noMore.next = true;
                } else {
                    this.messageError(res.message);
                }
                this._reload$.next();
            });
    }

    // Đổi văn bản thay cho mục lịch sử hiện tại, giữ bộ lọc + tên metadata; đã hỏi / đã lưu nên guard không hỏi lại
    private openSubmission(submissionId: number) {
        this._allowLeave = true;
        this.router.navigate([PROJECT_URL, this._projectId, 'metadata', this._documentTypeId, 'check', submissionId], {
            queryParams: { ...this.query, [DOCUMENT_TYPE_NAME_PARAM]: this._documentTypeName || null },
            replaceUrl: true,
        });
    }

    // Mọi lỗi: toast câu BE, giữ giá trị đang gõ; 826 / 316 / 323 → tải lại dự án + văn bản; 820 → trạng thái trống (43.18)
    private handleSaveError(res: IBaseResponse, isRetry: boolean) {
        if (res.code === SUBMISSION_ERROR_CODE.NOT_ASSIGNED) {
            this.handleSubmissionError(res);
            return;
        }
        if (res.code === SUBMISSION_ERROR_CODE.SUBMISSION_CHANGED) {
            this.resolveConflict(isRetry);
            return;
        }
        this.messageError(res.message);
        if (RELOAD_AFTER_SAVE_CODES.includes(res.code)) {
            this.reloadProjectAndSubmission();
        }
    }

    // Lưu bị chặn vì văn bản vừa đổi: tải bản mới nhất rồi gộp với phần đang gõ.
    // Trạng thái đổi (vd. QA vừa trả) → chỉ áp bản mới, không tự lưu; không xung đột → tự lưu lại một lần; có xung đột → hộp chọn từng ô
    private resolveConflict(isRetry: boolean) {
        const current = this.submission!;
        const typedValues = Object.fromEntries(this.visibleFields.map((field) => [field.documentFieldId, this.form.controls[field.documentFieldId].value]));
        this.resolvingConflict = true;
        this._submissionService
            .findById(current.id, this.detailQuery())
            .pipe(
                finalize(() => (this.resolvingConflict = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (current !== this.submission || !this.isResponseSucceed(res)) return;
                const latest = res.data;
                if (latest.statusCheck !== current.statusCheck || latest.statusQa !== current.statusQa) {
                    this.keepTypedValues(latest);
                    this.messageInfo('Văn bản vừa được sửa');
                    return;
                }
                const merge = mergeSubmissionFields(current.fields, typedValues, latest.fields);
                this.applySubmission(latest);
                for (const field of this.visibleFields) {
                    this.form.controls[field.documentFieldId].setValue(merge.values[field.documentFieldId] ?? field.data);
                }
                this.autoMergedFieldIds = new Set(merge.autoMergedFieldIds);
                if (this.readonlyBanner) return;
                if (merge.conflicts.length) {
                    const autoMergedIds = this.autoMergedFieldIds;
                    this.mergeAutoMergedNames = this.visibleFields.filter((field) => autoMergedIds.has(field.documentFieldId)).map((field) => field.name);
                    this.mergeConflicts = merge.conflicts;
                    this.mergeVisible = true;
                } else if (isRetry) {
                    this.messageInfo('Văn bản vừa được sửa');
                } else {
                    this.submitCheck(true);
                }
            });
    }

    // "Lưu bản đã chọn": áp giá trị đã chọn của từng ô xung đột rồi lưu với mốc mới
    saveMergeChoices(values: Record<number, string>) {
        for (const [documentFieldId, value] of Object.entries(values)) {
            this.form.controls[documentFieldId]?.setValue(value);
        }
        this.mergeVisible = false;
        this.submitCheck(true);
    }

    // Dòng phụ dưới ô lấy bản người khác khi tự gộp; nhường chỗ cho chú thích trường QA đánh sai
    isAutoMerged(field: ISubmissionField) {
        return this.autoMergedFieldIds.has(field.documentFieldId) && !this.isEdited(field);
    }

    private reloadProjectAndSubmission() {
        this._projectService
            .findById(this._projectId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res, false)) return this.handleProjectError(res);
                this.project = res.data;
                this._reload$.next();
            });
    }

    private messageInfo(detail: string) {
        this._messageService.add({ closable: true, severity: 'info', detail, life: 4000 });
    }

    private detailQuery(): IFindSubmissionDetail {
        return { ...this.buildFilter(), includePosition: true };
    }

    // Bộ lọc mang theo từ màn danh sách (43.2); view chỉ để quay về đúng chế độ, không gửi BE
    private buildFilter(): ISubmissionFilter {
        const { pageNumber, pageSize, view, ...filter } = this.query;
        return { ...filter, projectId: this._projectId, documentTypeId: this._documentTypeId };
    }

    private navigateToList() {
        this.router.navigate([PROJECT_URL, this._projectId, 'metadata', this._documentTypeId], { queryParams: this.query });
    }

    // 820 → trạng thái trống; 305 / 319 → về màn danh sách; còn lại xử lý như lỗi dự án (43.17)
    private handleSubmissionError(res: IBaseResponse) {
        if (res.code === SUBMISSION_ERROR_CODE.NOT_ASSIGNED) {
            this.submission = undefined;
            this.isNotAssigned = true;
            return;
        }
        if (res.code === SUBMISSION_ERROR_CODE.SUBMISSION_NOT_FOUND || res.code === SUBMISSION_ERROR_CODE.NOT_IN_DOCUMENT_TYPE) {
            this.messageError(res.message);
            this.navigateToList();
            return;
        }
        this.handleProjectError(res);
    }

    // 303 / 301 / 312 → về danh sách dự án như màn danh sách (42.15); lỗi khác giữ màn
    private handleProjectError(res: IBaseResponse) {
        this.messageError(res.message);
        if (
            res.code === SUBMISSION_ERROR_CODE.PROJECT_NOT_FOUND ||
            res.code === SUBMISSION_ERROR_CODE.DOCUMENT_TYPE_NOT_FOUND ||
            res.code === SUBMISSION_ERROR_CODE.DOCUMENT_TYPE_NOT_IN_PROJECT
        ) {
            this.router.navigate([PROJECT_URL]);
        }
    }

    private saveLayout(layout: ISubmissionLayout) {
        this.layout = layout;
        writeSubmissionLayout(layout);
    }
}
