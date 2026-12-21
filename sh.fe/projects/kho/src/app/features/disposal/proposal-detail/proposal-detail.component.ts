import { Component, DestroyRef, HostListener, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { AppInputTextComponent, BaseComponent, ITableBadge, PageHeader, SharedImports, StatusBadge, Utils } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { CheckboxModule } from 'primeng/checkbox';
import { PaginatorModule } from 'primeng/paginator';
import { ProgressBarModule } from 'primeng/progressbar';
import { TabsModule } from 'primeng/tabs';
import { EMPTY, finalize, of, Subscription, switchMap, timer } from 'rxjs';
import { IDisposalListItem } from '@/models/disposal-list.model';
import { IDisposalProposalDetail, IDisposalProposalItem } from '@/models/disposal-proposal.model';
import { DisposalProposalService } from '@/services/disposal-proposal.service';
import { SharedService } from '@/services/shared.service';
import { openPdfDialog } from '@/shared/components/pdf-dialog/pdf-dialog.component';
import { findBadge } from '@/shared/constants/archive.constants';
import {
    DISPOSAL_APPRAISAL,
    DISPOSAL_APPRAISALS,
    DISPOSAL_EXECUTE_STATUS,
    DISPOSAL_LEVEL,
    DISPOSAL_PROPOSAL_MAX_LENGTH,
    DISPOSAL_PROPOSAL_PAGE_SIZE,
    DISPOSAL_PROPOSAL_POLL_MS,
    DISPOSAL_PROPOSAL_STATUS,
    DISPOSAL_PROPOSAL_STATUSES,
    DISPOSAL_PROPOSAL_URL,
} from '@/shared/constants/disposal.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { readErrorResponse } from '@/shared/utils/file-response';
import { IHasUnsavedChanges } from '../../category/form-template/unsaved-changes.guard';
import { ProposalAddDialogComponent } from '../proposal-add-dialog/proposal-add-dialog.component';
import { ProposalDecisionDialogComponent } from '../proposal-decision-dialog/proposal-decision-dialog.component';
import { ProposalExecuteDialogComponent } from '../proposal-execute-dialog/proposal-execute-dialog.component';
import { ProposalReturnDialogComponent } from '../proposal-return-dialog/proposal-return-dialog.component';

const PROPOSAL_TABS = { ITEMS: 'items', HISTORY: 'history' } as const;
const EDITABLE_STATUSES: readonly number[] = [DISPOSAL_PROPOSAL_STATUS.DRAFT, DISPOSAL_PROPOSAL_STATUS.RETURNED];
const DECIDED_STATUSES: readonly number[] = [
    DISPOSAL_PROPOSAL_STATUS.DECIDED,
    DISPOSAL_PROPOSAL_STATUS.EXECUTING,
    DISPOSAL_PROPOSAL_STATUS.COMPLETED,
];

// Một đề nghị hủy (TT05 Đ50), màn theo vai trò: viên chức sửa / gửi / thực hiện hủy, cơ quan quản lý nhà nước cho ý kiến từng dòng,
// Lãnh đạo nhập quyết định. Dòng và ý kiến sửa tại chỗ, chưa gửi mà rời màn thì hỏi lại
@Component({
    selector: 'app-proposal-detail',
    imports: [
        SharedImports,
        PageHeader,
        StatusBadge,
        TabsModule,
        PaginatorModule,
        ProgressBarModule,
        CheckboxModule,
        AppInputTextComponent,
    ],
    templateUrl: './proposal-detail.component.html',
})
export class ProposalDetailComponent extends BaseComponent implements IHasUnsavedChanges {
    private readonly _proposalService = inject(DisposalProposalService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);
    private readonly _proposalId = Number(this._activatedRoute.snapshot.paramMap.get('id'));
    private _pollSubscription?: Subscription;

    readonly tabs = PROPOSAL_TABS;
    readonly statuses = DISPOSAL_PROPOSAL_STATUS;
    readonly appraisal = DISPOSAL_APPRAISAL;
    readonly appraisals = DISPOSAL_APPRAISALS;
    readonly documentLevel = DISPOSAL_LEVEL.DOCUMENT;
    readonly maxLength = DISPOSAL_PROPOSAL_MAX_LENGTH;
    readonly pageSize = DISPOSAL_PROPOSAL_PAGE_SIZE;

    proposal: IDisposalProposalDetail | null = null;
    items: IDisposalProposalItem[] = [];
    breadcrumbs: MenuItem[] = [];
    activeTab: string = PROPOSAL_TABS.ITEMS;
    note = new FormControl('', { nonNullable: true });
    opinion = new FormControl('', { nonNullable: true });
    first = 0;
    dirty = false;
    showErrors = false;
    saving = false;
    acting = false;
    exporting = false;

    override ngOnInit(): void {
        this.load();
    }

    get statusBadge() {
        return findBadge(DISPOSAL_PROPOSAL_STATUSES, this.proposal!.status);
    }

    get canEdit() {
        return (
            EDITABLE_STATUSES.includes(this.proposal!.status) &&
            this._sharedService.isGranted(PermissionConstants.FUNCTION_DISPOSAL_PROPOSE)
        );
    }

    get canAppraise() {
        return (
            this.proposal!.status === DISPOSAL_PROPOSAL_STATUS.PENDING_APPRAISAL &&
            this._sharedService.isGranted(PermissionConstants.FUNCTION_DISPOSAL_APPRAISE)
        );
    }

    get canDecide() {
        return (
            this.proposal!.status === DISPOSAL_PROPOSAL_STATUS.APPRAISED &&
            this.proposal!.agreedCount > 0 &&
            this._sharedService.isGranted(PermissionConstants.FUNCTION_DISPOSAL_DECIDE)
        );
    }

    // Còn dòng lỗi thì đề nghị ở Đang hủy, được chạy lại
    get canExecute() {
        return (
            (this.proposal!.status === DISPOSAL_PROPOSAL_STATUS.DECIDED || this.isExecuting) &&
            !this.proposal!.isTaskRunning &&
            this._sharedService.isGranted(PermissionConstants.FUNCTION_DISPOSAL_EXECUTE)
        );
    }

    get isExecuting() {
        return this.proposal!.status === DISPOSAL_PROPOSAL_STATUS.EXECUTING;
    }

    get isDecided() {
        return DECIDED_STATUSES.includes(this.proposal!.status);
    }

    get isAppraised() {
        return this.isDecided || this.proposal!.status === DISPOSAL_PROPOSAL_STATUS.APPRAISED;
    }

    get shownItems() {
        return this.items.slice(this.first, this.first + this.pageSize);
    }

    get unanswered() {
        return this.items.filter((item) => !item.appraisalResult).length;
    }

    noteMissing(item: IDisposalProposalItem) {
        return item.appraisalResult === DISPOSAL_APPRAISAL.DISAGREED && !item.appraisalNote?.trim();
    }

    appraisalBadge(item: IDisposalProposalItem): ITableBadge {
        return item.appraisalResult === DISPOSAL_APPRAISAL.AGREED
            ? { label: 'Đồng ý hủy', tone: 'green' }
            : { label: 'Không đồng ý → Giữ lại', tone: 'gray' };
    }

    executeBadge(item: IDisposalProposalItem): ITableBadge {
        if (item.executeStatus === DISPOSAL_EXECUTE_STATUS.DESTROYED) return { label: 'Đã hủy', tone: 'green' };
        return item.executeStatus === DISPOSAL_EXECUTE_STATUS.ERROR ? { label: 'Lỗi', tone: 'red' } : { label: 'Chờ', tone: 'gray' };
    }

    // Đang thực hiện hủy thì hẹn hỏi lại, lần hỏi lỗi mạng vẫn hẹn tiếp
    load() {
        this._pollSubscription?.unsubscribe();
        this.loading = true;
        this._proposalService
            .findById(this._proposalId)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe({
                next: (res) => {
                    if (!this.isResponseSucceed(res)) {
                        if (!this.proposal) this.router.navigateByUrl(DISPOSAL_PROPOSAL_URL);
                        return;
                    }
                    this.proposal = res.data;
                    this.items = res.data.items;
                    this.first = Math.min(this.first, this.lastPageFirst());
                    this.breadcrumbs = [
                        { label: 'Hủy tài liệu' },
                        { label: 'Đề nghị hủy', routerLink: DISPOSAL_PROPOSAL_URL },
                        { label: res.data.code },
                    ];
                    this.note.setValue(res.data.note ?? '');
                    this.opinion.setValue(res.data.appraisalOpinion ?? '');
                    this.dirty = false;
                    this.showErrors = false;
                    this.pollIfRunning();
                },
                error: () => this.pollIfRunning(),
            });
    }

    openAdd() {
        this._dialogService
            .open(ProposalAddDialogComponent, {
                header: `Thêm dòng từ danh mục năm ${this.proposal!.listYear}`,
                width: '60rem',
                modal: true,
                closable: true,
                data: {
                    listYear: this.proposal!.listYear,
                    proposalId: this.proposal!.id,
                    currentIds: new Set(this.items.map((item) => item.listItem.id)),
                },
            })
            ?.onClose.subscribe((added?: IDisposalListItem[]) => {
                if (!added?.length) return;
                this.goTo(this.items.length);
                this.items = [
                    ...this.items,
                    ...added.map((listItem) => ({
                        id: 0,
                        listItem,
                        warningAcknowledged: false,
                        appraisalResult: null,
                        appraisalResultName: null,
                        appraisalNote: null,
                        executeStatus: null,
                        executeStatusName: null,
                        executeError: null,
                        executedDate: null,
                    })),
                ];
                this.dirty = true;
            });
    }

    remove(item: IDisposalProposalItem) {
        this.items = this.items.filter((other) => other !== item);
        this.first = Math.min(this.first, this.lastPageFirst());
        this.dirty = true;
    }

    save() {
        if (this.hasUnseenWarning()) return;
        this.saving = true;
        this.update()
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã lưu đề nghị')) this.load();
            });
    }

    // Còn sửa dở thì lưu trước rồi mới gửi; gửi lỗi thì phần đã lưu vẫn giữ
    submit() {
        if (this.hasUnseenWarning()) return;
        const message = `Gửi ${this.items.length} dòng cho cơ quan quản lý nhà nước thẩm định? Gửi rồi không sửa được, trừ khi bị trả lại.`;
        this.confirmAction({ header: 'Gửi thẩm định', message }, () => {
            this.acting = true;
            (this.dirty ? this.update() : of(null))
                .pipe(
                    switchMap((res) => {
                        if (res && !this.isResponseSucceed(res)) return EMPTY;
                        this.dirty = false;
                        return this._proposalService.submit(this._proposalId);
                    }),
                    finalize(() => (this.acting = false)),
                    takeUntilDestroyed(this._destroyRef),
                )
                .subscribe((res) => {
                    if (this.isResponseSucceed(res, true, 'Đã gửi thẩm định')) this.load();
                });
        });
    }

    pick(item: IDisposalProposalItem, result: number) {
        item.appraisalResult = result;
        this.dirty = true;
    }

    agreeRemaining() {
        this.items.filter((item) => !item.appraisalResult).forEach((item) => (item.appraisalResult = DISPOSAL_APPRAISAL.AGREED));
        this.dirty = true;
    }

    openReturn() {
        this._dialogService
            .open(ProposalReturnDialogComponent, {
                header: 'Trả lại đề nghị',
                width: '36rem',
                modal: true,
                closable: true,
                data: { proposal: this.proposal },
            })
            ?.onClose.subscribe((returned) => returned && this.load());
    }

    // Mọi dòng phải có ý kiến, dòng Không đồng ý phải ghi lý do, có ý kiến chung; thiếu ở đâu thì chuyển tới trang có dòng đó
    appraise() {
        this.showErrors = true;
        if (this.unanswered) {
            this.goTo(this.items.findIndex((item) => !item.appraisalResult));
            this.messageWarning(`Còn ${this.unanswered} dòng chưa có ý kiến`);
            return;
        }
        const missingNote = this.items.findIndex((item) => this.noteMissing(item));
        if (missingNote >= 0) {
            this.goTo(missingNote);
            this.messageWarning(`Nhập ghi chú cho dòng Không đồng ý ${this.items[missingNote].listItem.code}`);
            return;
        }
        const opinion = this.opinion.value?.trim();
        if (!opinion) {
            this.messageWarning('Nhập ý kiến chung');
            return;
        }
        const disagreed = this.items.filter((item) => item.appraisalResult === DISPOSAL_APPRAISAL.DISAGREED).length;
        const message =
            `Đồng ý hủy ${this.items.length - disagreed} dòng, không đồng ý ${disagreed} dòng (chuyển Giữ lại ngay). ` +
            'Hoàn tất rồi không sửa được.';
        this.confirmAction({ header: 'Hoàn tất thẩm định', message }, () => {
            this.acting = true;
            this._proposalService
                .appraise(this._proposalId, {
                    opinion,
                    items: this.items.map((item) => ({
                        id: item.id,
                        result: item.appraisalResult!,
                        note: item.appraisalNote?.trim() ?? '',
                    })),
                })
                .pipe(
                    finalize(() => (this.acting = false)),
                    takeUntilDestroyed(this._destroyRef),
                )
                .subscribe((res) => {
                    if (this.isResponseSucceed(res, true, 'Đã hoàn tất thẩm định')) this.load();
                });
        });
    }

    exportAppraisal() {
        this.exporting = true;
        this._proposalService
            .exportAppraisal(this._proposalId)
            .pipe(
                finalize(() => (this.exporting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe(async (response) => {
                const error = await readErrorResponse(response);
                if (error) this.isResponseSucceed(error);
                else Utils.makeDownload(response, this._proposalService.api);
            });
    }

    openDecision() {
        this._dialogService
            .open(ProposalDecisionDialogComponent, {
                header: 'Quyết định hủy tài liệu',
                width: '34rem',
                modal: true,
                closable: true,
                data: { proposal: this.proposal },
            })
            ?.onClose.subscribe((saved) => saved && this.load());
    }

    openDecisionFile() {
        openPdfDialog(
            this._dialogService,
            `Quyết định ${this.proposal!.decisionNo}`,
            this._proposalService.findDecisionFileUrl(this._proposalId),
        );
    }

    openExecute() {
        this._dialogService
            .open(ProposalExecuteDialogComponent, {
                header: 'Thực hiện hủy tài liệu',
                width: '36rem',
                modal: true,
                closable: true,
                data: { proposal: this.proposal },
            })
            ?.onClose.subscribe((started) => started && this.load());
    }

    canDeactivate(): boolean | Promise<boolean> {
        if (!this.dirty) return true;
        return new Promise((resolve) =>
            this._confirmationService.confirm({
                header: 'Bỏ thay đổi?',
                message: 'Đề nghị có thay đổi chưa lưu. Rời trang sẽ bỏ các thay đổi này.',
                icon: 'pi pi-exclamation-triangle',
                closable: true,
                closeOnEscape: true,
                rejectButtonProps: { label: 'Ở lại', severity: 'secondary', outlined: true },
                acceptButtonProps: { label: 'Bỏ thay đổi', severity: 'danger' },
                accept: () => resolve(true),
                reject: () => resolve(false),
            }),
        );
    }

    // Đóng tab / tải lại trang khi còn thay đổi chưa lưu thì trình duyệt tự hỏi
    @HostListener('window:beforeunload', ['$event'])
    onBeforeUnload(event: BeforeUnloadEvent) {
        if (this.dirty) event.preventDefault();
    }

    private update() {
        return this._proposalService.update(this._proposalId, {
            note: this.note.value?.trim() ?? '',
            items: this.items.map((item) => ({ listItemId: item.listItem.id, warningAcknowledged: item.warningAcknowledged })),
        });
    }

    private hasUnseenWarning() {
        const unseen = this.items.filter((item) => item.listItem.warnings.length && !item.warningAcknowledged);
        if (!unseen.length) return false;
        this.goTo(this.items.indexOf(unseen[0]));
        this.messageWarning(`Còn ${unseen.length} dòng có cảnh báo chưa tích Đã xem cảnh báo`);
        return true;
    }

    private goTo(index: number) {
        this.activeTab = PROPOSAL_TABS.ITEMS;
        this.first = Math.floor(index / this.pageSize) * this.pageSize;
    }

    private lastPageFirst() {
        return Math.floor(Math.max(this.items.length - 1, 0) / this.pageSize) * this.pageSize;
    }

    private pollIfRunning() {
        if (!this.proposal?.isTaskRunning) return;
        this._pollSubscription = timer(DISPOSAL_PROPOSAL_POLL_MS)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.load());
    }
}
