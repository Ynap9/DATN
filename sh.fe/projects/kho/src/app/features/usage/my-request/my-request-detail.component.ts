import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { BaseComponent, IBaseResponse, ITableBadge, PageHeader, SharedImports, StatusBadge, Utils } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { finalize } from 'rxjs';
import { IUsageCopy } from '@/models/usage-copy.model';
import { IUsageRequestDetail, IUsageRequestItem } from '@/models/usage-request.model';
import { UsageCopyService } from '@/services/usage-copy.service';
import { UsageRequestService } from '@/services/usage-request.service';
import { findBadge } from '@/shared/constants/archive.constants';
import { COPY_KIND, COPY_STATUS, COPY_STATUSES, REQUEST_ITEM_STATUSES, REQUEST_KIND, REQUEST_STATUS, REQUEST_STATUSES, USAGE_MY_REQUEST_URL } from '@/shared/constants/usage.constants';
import { readErrorResponse } from '@/shared/utils/file-response';
import { UsageReadingDialogComponent } from '../shared/usage-reading-dialog.component';
import { UsageRequestHistoryComponent } from '../shared/usage-request-history.component';
import { UsageRequestInfoComponent } from '../shared/usage-request-info.component';

const DOWNLOAD_KINDS: number[] = [COPY_KIND.COPY, COPY_KIND.CERTIFIED, COPY_KIND.DIP, COPY_KIND.INFO_RESULT];

// Phiếu của độc giả: kết quả từng dòng đã duyệt (lý do khi không duyệt), Đọc bản đọc / Tải bản cấp còn hạn; huỷ được khi còn Chờ xét
@Component({
    selector: 'app-my-request-detail',
    imports: [SharedImports, PageHeader, StatusBadge, UsageRequestInfoComponent, UsageRequestHistoryComponent],
    templateUrl: './my-request-detail.component.html',
})
export class MyRequestDetailComponent extends BaseComponent {
    private readonly _usageRequestService = inject(UsageRequestService);
    private readonly _usageCopyService = inject(UsageCopyService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly kinds = REQUEST_KIND;
    breadcrumbs: MenuItem[] = [];
    request: IUsageRequestDetail | null = null;
    statusBadge: ITableBadge | null = null;
    copies: IUsageCopy[] = [];
    notFound = false;
    saving = false;
    downloadingId: number | null = null;

    get canCancel() {
        return this.request?.status === REQUEST_STATUS.WAITING;
    }

    override ngOnInit(): void {
        this._activatedRoute.paramMap.pipe(takeUntilDestroyed(this._destroyRef)).subscribe((params) => this.load(Number(params.get('id'))));
    }

    back() {
        this.router.navigateByUrl(USAGE_MY_REQUEST_URL);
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

    canRead(copy: IUsageCopy) {
        return copy.kind === COPY_KIND.READING && copy.status === COPY_STATUS.READY && copy.canOpen && copy.documents.length > 0;
    }

    canDownload(copy: IUsageCopy) {
        return DOWNLOAD_KINDS.includes(copy.kind) && copy.status === COPY_STATUS.READY && copy.canOpen;
    }

    cancel() {
        const request = this.request!;
        this.confirmAction({ header: 'Huỷ phiếu', message: `Huỷ phiếu ${request.code}? Phiếu đã huỷ không gửi lại được.` }, () => {
            this.saving = true;
            this._usageRequestService
                .cancel(request.id)
                .pipe(
                    finalize(() => (this.saving = false)),
                    takeUntilDestroyed(this._destroyRef),
                )
                .subscribe((res) => {
                    if (this.isResponseSucceed(res, true, 'Đã huỷ phiếu')) this.load(request.id);
                });
        });
    }

    read(copy: IUsageCopy) {
        this._dialogService.open(UsageReadingDialogComponent, {
            header: `Bản đọc · ${copy.fileCode ?? ''}`,
            modal: true,
            closable: true,
            width: '90vw',
            data: { documents: copy.documents },
        });
    }

    download(copy: IUsageCopy) {
        this.downloadingId = copy.id;
        this._usageCopyService
            .download(copy.id)
            .pipe(
                finalize(() => (this.downloadingId = null)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe({
                next: async (response) => {
                    const error = await readErrorResponse(response);
                    if (error) {
                        this.isResponseSucceed(error as IBaseResponse);
                        return;
                    }
                    Utils.makeDownload(response, this._usageCopyService.downloadUrl(copy.id));
                    this.loadCopies(this.request!.id);
                },
                error: () => this.messageError('Không tải được tệp'),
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
                this.request = res.data;
                this.statusBadge = findBadge(REQUEST_STATUSES, res.data.status);
                this.breadcrumbs = [{ label: 'Khai thác' }, { label: 'Phiếu của tôi', routerLink: USAGE_MY_REQUEST_URL }, { label: res.data.code }];
                this.loadCopies(id);
            });
    }

    private loadCopies(requestId: number) {
        this._usageCopyService
            .findByRequest(requestId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res, false)) this.copies = res.data;
            });
    }
}
