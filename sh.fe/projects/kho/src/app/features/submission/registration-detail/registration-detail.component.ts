import { ChangeDetectorRef, Component, DestroyRef, inject, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import {
    AppCalendarComponent,
    AppInputNumberComponent,
    AppInputTextComponent,
    AppSelectComponent,
    BaseComponent,
    IBaseResponse,
    ITableBadge,
    PageHeader,
    SharedImports,
    StatusBadge,
    Utils,
} from '@app/ui';
import { MenuItem } from 'primeng/api';
import { DialogModule } from 'primeng/dialog';
import { RadioButtonModule } from 'primeng/radiobutton';
import { SelectModule } from 'primeng/select';
import { TabsModule } from 'primeng/tabs';
import { HttpResponse } from '@angular/common/http';
import { finalize, Observable, of, switchMap } from 'rxjs';
import {
    ICatalogItem,
    IRegistrationDetail,
    IRegistrationFonds,
    ISaveRegistration,
} from '@/models/submission-registration.model';
import { SubmissionRegistrationService } from '@/services/submission-registration.service';
import { FONDS_CLASSIFICATION_TYPES } from '@/shared/constants/archive.constants';
import {
    CATALOG_ACCESS_MODES,
    CATALOG_SOURCES,
    CATALOG_TYPE,
    CATALOG_TYPES,
    PACKAGE_TAB_STATUSES,
    PACKAGE_UPLOAD_STATUSES,
    PAPER_STATUSES,
    REGISTRATION_MAX_LENGTH,
    REGISTRATION_STATUS,
    REGISTRATION_STATUSES,
    REGISTRATION_URL,
    REJECT_REASONS,
    SUBMIT_METHOD,
    SUBMIT_METHODS,
} from '@/shared/constants/submission.constants';
import { readErrorResponse } from '@/shared/utils/file-response';
import { SharedService } from '@/services/shared.service';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { RegistrationHandoverComponent } from '../registration-handover/registration-handover.component';
import { RegistrationPackagesComponent } from '../registration-packages/registration-packages.component';
import { RegistrationResultComponent } from '../registration-result/registration-result.component';

const TABS = {
    INFO: 'info',
    CATALOG: 'catalog',
    LETTER: 'letter',
    PACKAGES: 'packages',
    RESULT: 'result',
    HISTORY: 'history',
} as const;

const DATE_LENGTH = 10;

type CatalogRow = ICatalogItem & { commentDraft?: string | null };

function trimOrNull(value: string | null | undefined): string | null {
    const trimmed = (value ?? '').trim();
    return trimmed ? trimmed : null;
}

// Chi tiết đăng ký nộp (TT05 Đ20.3): cơ quan nộp lập / sửa / gửi khi Nháp hoặc Cần sửa mục lục; viên chức xét khi Chờ xác nhận (Đ21)
@Component({
    selector: 'app-registration-detail',
    imports: [
        SharedImports,
        PageHeader,
        StatusBadge,
        TabsModule,
        DialogModule,
        RadioButtonModule,
        SelectModule,
        AppInputTextComponent,
        AppInputNumberComponent,
        AppSelectComponent,
        AppCalendarComponent,
        RegistrationPackagesComponent,
        RegistrationHandoverComponent,
        RegistrationResultComponent,
    ],
    templateUrl: './registration-detail.component.html',
})
export class RegistrationDetailComponent extends BaseComponent {
    private readonly _registrationService = inject(SubmissionRegistrationService);
    private readonly _destroyRef = inject(DestroyRef);
    private readonly _sharedService = inject(SharedService);
    private readonly _changeDetectorRef = inject(ChangeDetectorRef);
    private readonly _packagesComponent = viewChild(RegistrationPackagesComponent);

    // Viên chức tiếp nhận nộp hộ gói và lập biên bản khi đăng ký nộp Trực tiếp (TT05 Đ22.2)
    readonly canReceive = this._sharedService.isGranted(PermissionConstants.FUNCTION_SUBMISSION_RECEIVE);
    handoverVisible = false;
    readonly isAgency = this._sharedService.isGranted(PermissionConstants.FUNCTION_REGISTRATION_SUBMIT);
    readonly resultTab = viewChild(RegistrationResultComponent);

    readonly tabs = TABS;
    readonly maxLength = REGISTRATION_MAX_LENGTH;
    readonly catalogTypes = CATALOG_TYPES;
    readonly paperStatuses = PAPER_STATUSES;
    readonly submitMethods = SUBMIT_METHODS;
    readonly classificationTypes = FONDS_CLASSIFICATION_TYPES;
    readonly accessModes = CATALOG_ACCESS_MODES;
    readonly sources = CATALOG_SOURCES;
    readonly rejectReasons = REJECT_REASONS;
    readonly status = REGISTRATION_STATUS;
    readonly catalogType = CATALOG_TYPE;

    // Route lập mới không có tham số id
    readonly isNew = !this._activatedRoute.snapshot.paramMap.has('id');
    registrationId = this.isNew ? 0 : Number(this._activatedRoute.snapshot.paramMap.get('id'));
    detail: IRegistrationDetail | null = null;
    agencyName = '';
    agencyCode = '';
    fonds: IRegistrationFonds[] = [];
    statusBadge: ITableBadge | null = null;
    breadcrumbs: MenuItem[] = [{ label: 'Thu nộp' }, { label: 'Đăng ký nộp', routerLink: REGISTRATION_URL }];
    activeTab: string = TABS.INFO;
    canEdit = false;
    saving = false;

    catalogRows: CatalogRow[] = [];
    catalogDirty = false;
    savingCatalog = false;
    reviewNote = '';

    agreeVisible = false;
    rejectVisible = false;
    reviewFonds: IRegistrationFonds[] = [];
    agreeForm = new FormGroup({
        fondsId: new FormControl<number | null>(null, Validators.required),
        agreedRequirement: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
        agreedMethod: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
        agreedFromDate: new FormControl<string | null>(null, Validators.required),
        agreedToDate: new FormControl<string | null>(null, Validators.required),
    });
    rejectReason: number | null = null;
    rejectNote = '';

    override form = new FormGroup({
        submissionSymbol: new FormControl('', { nonNullable: true }),
        fondsId: new FormControl<number | null>(null),
        proposedFondsName: new FormControl('', { nonNullable: true }),
        classificationType: new FormControl<number | null>(null),
        digitizationProject: new FormControl('', { nonNullable: true }),
        contentSummary: new FormControl('', { nonNullable: true }),
        catalogType: new FormControl<number | null>(CATALOG_TYPE.DOSSIER, Validators.required),
        currentArchiveYear: new FormControl<number | null>(null, Validators.required),
        paperStatus: new FormControl<number | null>(null),
        paperNote: new FormControl('', { nonNullable: true }),
        totalSize: new FormControl<number | null>(null),
        expectedSubmitDate: new FormControl<string | null>(null),
        submitMethod: new FormControl<number | null>(null),
        contactName: new FormControl('', { nonNullable: true }),
        contactTitle: new FormControl('', { nonNullable: true }),
        contactPhone: new FormControl('', { nonNullable: true }),
        contactEmail: new FormControl('', { nonNullable: true, validators: [Validators.email] }),
        specialNote: new FormControl('', { nonNullable: true }),
    });

    override ngOnInit(): void {
        if (this.isNew) {
            this.breadcrumbs = [...this.breadcrumbs, { label: 'Đăng ký mới' }];
            this.canEdit = true;
            this._registrationService
                .findCurrentAgency()
                .pipe(takeUntilDestroyed(this._destroyRef))
                .subscribe((res) => {
                    if (!this.isResponseSucceed(res)) {
                        this.router.navigate([REGISTRATION_URL]);
                        return;
                    }
                    // SuperAdmin không thuộc cơ quan nộp nào: BE trả null, màn vẫn mở để xem
                    this.agencyName = res.data?.name ?? '';
                    this.agencyCode = res.data?.code ?? '';
                });
            this.loadFonds();
            return;
        }
        this.load();
    }

    get title() {
        return this.isNew ? 'Đăng ký nộp mới' : (this.detail?.code ?? 'Đăng ký nộp (chưa gửi)');
    }

    // Tab Gói đã nộp hiện từ khi kho Đồng ý (TN-B)
    get showPackagesTab() {
        return !!this.detail && PACKAGE_TAB_STATUSES.includes(this.detail.status);
    }

    // Khối Kết quả dành cho cơ quan nộp khi đăng ký Hoàn thành; kho xem ở màn Phê duyệt
    get showResultTab() {
        return this.isAgency && this.detail?.status === REGISTRATION_STATUS.COMPLETED;
    }

    get isDirect() {
        return this.detail?.submitMethod === SUBMIT_METHOD.DIRECT;
    }

    get canDirectUpload() {
        return this.canReceive && this.isDirect && PACKAGE_UPLOAD_STATUSES.includes(this.detail!.status);
    }

    get canHandover() {
        return this.canReceive && this.isDirect && this.showPackagesTab;
    }

    get catalogItemCount() {
        return this.detail?.totalItemCount ?? 0;
    }

    get isDossierCatalog() {
        return (this.detail?.catalogType ?? this.form.controls.catalogType.value) === CATALOG_TYPE.DOSSIER;
    }

    get selectedRejectReason() {
        return REJECT_REASONS.find((reason) => reason.value === this.rejectReason) ?? null;
    }

    optionLabel(options: { value: string; label: string }[], value: string | null | undefined) {
        return options.find((option) => option.value === value)?.label ?? value ?? '';
    }

    load() {
        this.loading = true;
        this._registrationService
            .findById(this.registrationId)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) {
                    this.router.navigate([REGISTRATION_URL]);
                    return;
                }
                this.applyDetail(res.data);
            });
    }

    // Nộp hộ: mở tab Gói đã nộp rồi mở hộp nộp gói của tab (vẽ tab ngay: app gộp lượt vẽ nên setTimeout chạy trước khi tab có)
    openDirectUpload() {
        this.activeTab = TABS.PACKAGES;
        this._changeDetectorRef.detectChanges();
        this._packagesComponent()?.openUpload();
    }

    onTabChange(value: string | number | undefined) {
        this.activeTab = String(value);
    }

    // Lưu nháp: chỉ cần loại mục lục + năm nộp vào lưu trữ hiện hành; ô khác BE kiểm lúc Gửi
    saveDraft() {
        if (this.isFormInvalid()) return;
        this.saving = true;
        this.saveInfo()
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => this.afterSave(res, 'Đã lưu nháp'));
    }

    // Gửi: lưu thông tin đang sửa rồi gửi; cảnh báo hạn nộp chỉ báo, không chặn
    submit() {
        if (this.isFormInvalid()) return;
        if (this.catalogDirty) {
            this.messageWarning('Mục lục có thay đổi chưa lưu: bấm Lưu mục lục trước khi gửi');
            this.activeTab = TABS.CATALOG;
            return;
        }
        this.confirmAction({ header: 'Gửi đăng ký', message: 'Gửi đăng ký cho kho xét? Sau khi gửi, cơ quan không sửa được cho tới khi kho trả lại.' }, () => {
            this.saving = true;
            this.saveInfo()
                .pipe(
                    switchMap((res) => (this.isResponseSucceed(res) ? this._registrationService.submit(this.registrationId) : of(null))),
                    finalize(() => (this.saving = false)),
                    takeUntilDestroyed(this._destroyRef),
                )
                .subscribe((res) => {
                    if (!res) return;
                    if (this.isResponseSucceed(res, true, `Đã gửi đăng ký ${res.data?.code ?? ''}`)) {
                        if (res.data.warning) this.messageWarning(res.data.warning);
                        this.load();
                    }
                });
        });
    }

    deleteDraft() {
        this.confirmDelete({ header: 'Xóa đăng ký nháp', message: 'Xóa đăng ký nháp này cùng mục lục và văn bản đề nghị?' }, () => {
            this._registrationService
                .delete(this.registrationId)
                .pipe(takeUntilDestroyed(this._destroyRef))
                .subscribe((res) => {
                    if (this.isResponseSucceed(res, true, 'Đã xóa đăng ký nháp')) this.router.navigate([REGISTRATION_URL]);
                });
        });
    }

    onFondsChange() {
        // Chọn phông thì gợi sẵn phương án phân loại của phông, vẫn sửa được
        const fonds = this.fonds.find((item) => item.id === this.form.controls.fondsId.value);
        if (fonds?.classificationType) this.form.controls.classificationType.setValue(fonds.classificationType);
    }

    // ---- Mục lục
    addCatalogRow() {
        this.catalogRows = [...this.catalogRows, { code: '', title: '', accessMode: this.isDossierCatalog ? CATALOG_ACCESS_MODES[0].value : null }];
        this.catalogDirty = true;
    }

    removeCatalogRow(index: number) {
        this.catalogRows = this.catalogRows.filter((_, i) => i !== index);
        this.catalogDirty = true;
    }

    markCatalogDirty() {
        this.catalogDirty = true;
    }

    // Lưu cả bảng: BE xoá dòng cũ thêm dòng mới, nên ý kiến của kho trên dòng cũ mất
    saveCatalog() {
        const hasComments = this.detail?.catalogItems.some((item) => item.reviewComment);
        const run = () => {
            const items: ICatalogItem[] = this.catalogRows.map((row) => ({
                code: row.code,
                title: row.title,
                startDate: row.startDate || null,
                endDate: row.endDate || null,
                pageCount: row.pageCount ?? null,
                accessMode: row.accessMode ?? null,
                source: row.source ?? null,
                documentCount: row.documentCount ?? null,
                note: trimOrNull(row.note),
            }));
            this.savingCatalog = true;
            this._registrationService
                .replaceCatalog(this.registrationId, items)
                .pipe(
                    finalize(() => (this.savingCatalog = false)),
                    takeUntilDestroyed(this._destroyRef),
                )
                .subscribe((res) => {
                    if (this.isResponseSucceed(res, true, 'Đã lưu mục lục')) this.load();
                });
        };
        if (hasComments) {
            this.confirmAction({ header: 'Lưu mục lục', message: 'Lưu lại mục lục sẽ xoá các ý kiến của kho trên từng dòng. Tiếp tục?' }, run);
        } else {
            run();
        }
    }

    downloadTemplate() {
        this.download(this._registrationService.exportCatalogTemplate(this.detail?.catalogType ?? CATALOG_TYPE.DOSSIER));
    }

    exportCatalog() {
        this.download(this._registrationService.exportCatalog(this.registrationId));
    }

    onImportSelected(event: Event) {
        const input = event.target as HTMLInputElement;
        const file = input.files?.[0];
        input.value = '';
        if (!file) return;
        const run = () => {
            this.savingCatalog = true;
            this._registrationService
                .importCatalog(this.registrationId, file)
                .pipe(
                    finalize(() => (this.savingCatalog = false)),
                    takeUntilDestroyed(this._destroyRef),
                )
                .subscribe((res) => {
                    if (this.isResponseSucceed(res, true, `Đã nhập ${res.data ?? 0} dòng mục lục`)) this.load();
                });
        };
        this.confirmAction({ header: 'Nhập mục lục từ Excel', message: `Nhập ${file.name} sẽ ghi đè toàn bộ mục lục hiện có (và ý kiến của kho). Tiếp tục?` }, run);
    }

    // ---- Văn bản đề nghị
    onLetterSelected(event: Event) {
        const input = event.target as HTMLInputElement;
        const file = input.files?.[0];
        input.value = '';
        if (!file) return;
        this.saving = true;
        this._registrationService
            .uploadRequestLetter(this.registrationId, file)
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã tải văn bản đề nghị')) this.load();
            });
    }

    // ---- Xét
    saveComment(row: CatalogRow) {
        const comment = trimOrNull(row.commentDraft);
        if (comment === (row.reviewComment ?? null)) return;
        this._registrationService
            .commentCatalogItem(row.id!, comment)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, comment ? 'Đã lưu ý kiến' : 'Đã xoá ý kiến')) row.reviewComment = comment;
            });
    }

    returnRegistration() {
        this.confirmAction({ header: 'Trả lại để sửa', message: 'Trả đăng ký cho cơ quan sửa mục lục theo ý kiến của kho?' }, () => {
            this._registrationService
                .return(this.registrationId, trimOrNull(this.reviewNote))
                .pipe(takeUntilDestroyed(this._destroyRef))
                .subscribe((res) => {
                    if (this.isResponseSucceed(res, true, 'Đã trả lại để sửa mục lục')) this.load();
                });
        });
    }

    openAgree() {
        this.agreeForm.reset();
        this._registrationService
            .findReviewFonds(this.registrationId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.reviewFonds = res.data;
                // Cơ quan đã chọn phông thì điền sẵn; chưa có phông (chỉ có tên đề nghị) thì viên chức tạo ở màn Phông rồi chọn
                if (this.detail?.fondsId && res.data.some((fonds) => fonds.id === this.detail!.fondsId)) {
                    this.agreeForm.controls.fondsId.setValue(this.detail.fondsId);
                }
                this.agreeVisible = true;
            });
    }

    agree() {
        if (this.agreeForm.invalid) {
            this.agreeForm.markAllAsTouched();
            return;
        }
        const value = this.agreeForm.getRawValue();
        this._registrationService
            .agree(this.registrationId, {
                fondsId: value.fondsId,
                agreedRequirement: trimOrNull(value.agreedRequirement),
                agreedMethod: trimOrNull(value.agreedMethod),
                agreedFromDate: value.agreedFromDate,
                agreedToDate: value.agreedToDate,
            })
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã đồng ý đăng ký')) {
                    this.agreeVisible = false;
                    this.load();
                }
            });
    }

    openReject() {
        this.rejectReason = null;
        this.rejectNote = '';
        this.rejectVisible = true;
    }

    reject() {
        const reason = this.selectedRejectReason;
        if (!reason) {
            this.messageWarning('Chọn một lý do từ chối');
            return;
        }
        if (reason.noteLabel && !trimOrNull(this.rejectNote)) {
            this.messageWarning(`Ghi ${reason.noteLabel.toLowerCase()}`);
            return;
        }
        this._registrationService
            .reject(this.registrationId, { reason: reason.value, note: trimOrNull(this.rejectNote) })
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã từ chối đăng ký')) {
                    this.rejectVisible = false;
                    this.load();
                }
            });
    }

    private saveInfo(): Observable<IBaseResponse> {
        const value = this.form.getRawValue();
        const body: ISaveRegistration = {
            submissionSymbol: trimOrNull(value.submissionSymbol),
            fondsId: value.fondsId,
            proposedFondsName: trimOrNull(value.proposedFondsName),
            paperStatus: value.paperStatus,
            paperNote: trimOrNull(value.paperNote),
            contentSummary: trimOrNull(value.contentSummary),
            totalSize: value.totalSize,
            catalogType: value.catalogType,
            expectedSubmitDate: value.expectedSubmitDate,
            submitMethod: value.submitMethod,
            contactName: trimOrNull(value.contactName),
            contactTitle: trimOrNull(value.contactTitle),
            contactPhone: trimOrNull(value.contactPhone),
            contactEmail: trimOrNull(value.contactEmail),
            specialNote: trimOrNull(value.specialNote),
            classificationType: value.classificationType,
            currentArchiveYear: value.currentArchiveYear,
            digitizationProject: trimOrNull(value.digitizationProject),
        };
        return this.isNew ? this._registrationService.create(body) : this._registrationService.update(this.registrationId, body);
    }

    private afterSave(res: IBaseResponse, message: string) {
        if (!this.isResponseSucceed(res, true, message)) return;
        if (this.isNew) {
            const id = (res as IBaseResponse & { data: number }).data;
            // Route new và :id khác cấu hình nên Angular dựng lại màn theo id mới
            this.router.navigate([REGISTRATION_URL, id], { replaceUrl: true });
            return;
        }
        this.load();
    }

    private applyDetail(detail: IRegistrationDetail) {
        this.detail = detail;
        this.canEdit = detail.canEdit;
        this.agencyName = detail.agencyName;
        this.agencyCode = detail.agencyCode;
        const status = REGISTRATION_STATUSES.find((item) => item.value === detail.status);
        this.statusBadge = { label: status?.label ?? detail.statusName, tone: status?.tone ?? 'gray' };
        this.breadcrumbs = [{ label: 'Thu nộp' }, { label: 'Đăng ký nộp', routerLink: REGISTRATION_URL }, { label: this.title }];
        this.catalogRows = detail.catalogItems.map((item) => ({
            ...item,
            startDate: item.startDate?.substring(0, DATE_LENGTH) ?? null,
            endDate: item.endDate?.substring(0, DATE_LENGTH) ?? null,
            commentDraft: item.reviewComment ?? '',
        }));
        this.catalogDirty = false;
        this.reviewNote = detail.reviewNote ?? '';
        this.form.reset({
            submissionSymbol: detail.submissionSymbol ?? '',
            fondsId: detail.fondsId ?? null,
            proposedFondsName: detail.proposedFondsName ?? '',
            classificationType: detail.classificationType ?? null,
            digitizationProject: detail.digitizationProject ?? '',
            contentSummary: detail.contentSummary ?? '',
            catalogType: detail.catalogType,
            currentArchiveYear: detail.currentArchiveYear,
            paperStatus: detail.paperStatus ?? null,
            paperNote: detail.paperNote ?? '',
            totalSize: detail.totalSize ?? null,
            expectedSubmitDate: detail.expectedSubmitDate?.substring(0, DATE_LENGTH) ?? null,
            submitMethod: detail.submitMethod ?? null,
            contactName: detail.contactName ?? '',
            contactTitle: detail.contactTitle ?? '',
            contactPhone: detail.contactPhone ?? '',
            contactEmail: detail.contactEmail ?? '',
            specialNote: detail.specialNote ?? '',
        });
        if (detail.canEdit) {
            this.form.enable();
            // Mã yêu cầu đã cấp giữ nguyên nên ký hiệu nộp ghép trong mã không đổi nữa
            if (detail.code) this.form.controls.submissionSymbol.disable();
            // Đổi loại mục lục khi đã có dòng làm lệch cột: xoá hết dòng trước
            if (detail.totalItemCount > 0) this.form.controls.catalogType.disable();
            if (!this.fonds.length) this.loadFonds();
        } else {
            this.form.disable();
            // Ô chọn phông chỉ có phông Mở của cơ quan; khi chỉ xem thì đưa phông đã gắn vào danh sách để hiện tên
            if (detail.fondsId) this.fonds = [{ id: detail.fondsId, code: detail.fondsCode ?? '', name: detail.fondsName ?? '' }];
        }
    }

    private loadFonds() {
        this._registrationService
            .findFonds()
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res, false)) this.fonds = res.data;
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
        });
    }
}
