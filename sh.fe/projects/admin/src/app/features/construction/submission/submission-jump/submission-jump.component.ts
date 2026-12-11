import { Component, DestroyRef, ElementRef, inject, input, output, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputNumberModule } from 'primeng/inputnumber';
import { Popover, PopoverModule } from 'primeng/popover';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';
import { debounceTime, filter, finalize, Observable } from 'rxjs';
import { IFindPagingSubmission, IListSubmission, ISubmissionFilter } from '@/models/submission.model';
import { SubmissionService } from '@/services/submission.service';
import { BaseComponent } from '@/shared/base/base.component';
import { SUBMISSION_CHECK_STATUSES, SUBMISSION_QA_STATUSES } from '@/shared/constants/submission.constants';
import { IBaseResponsePaging } from '@/shared/models/request-paging.base.models';
import { withLocationPrefix } from '@/shared/utils/location-label';

export type SubmissionJumpMode = 'check' | 'qa';

const PAGE_SIZE = 10;
// Gõ số xong chờ chừng này mới tải trang chứa số đó
const NUMBER_DEBOUNCE_MS = 300;

interface IJumpRow {
    id: number;
    ordinal: number;
    fileName: string;
    location: string;
    status: { label: string; severity: (typeof SUBMISSION_CHECK_STATUSES)[number]['severity'] } | undefined;
}

// Ô "x / N" ở thanh trên màn Nhập liệu / QA: bấm (hoặc Ctrl + G) mở popover gõ số hoặc chọn văn bản quanh đó trong bộ lọc.
// Vị trí N = dòng N của paging cùng bộ lọc vì BE dùng chung bộ lọc + thứ tự Id cho paging, next / previous và position.
// Không điều hướng: trả Id để màn cha hỏi rời màn rồi mở
@Component({
    selector: 'app-submission-jump',
    imports: [ReactiveFormsModule, ButtonModule, InputNumberModule, PopoverModule, TagModule, TooltipModule],
    templateUrl: './submission-jump.component.html',
})
export class SubmissionJumpComponent extends BaseComponent {
    private readonly _submissionService = inject(SubmissionService);
    private readonly _destroyRef = inject(DestroyRef);
    private readonly _popover = viewChild.required<Popover>('popover');
    private readonly _trigger = viewChild.required<ElementRef<HTMLButtonElement>>('trigger');
    private readonly _numberInput = viewChild<ElementRef<HTMLElement>>('numberInput');

    // null: văn bản đang mở nằm ngoài bộ lọc
    position = input<number | null>(null);
    total = input<number | null>(null);
    filter = input.required<ISubmissionFilter>();
    mode = input.required<SubmissionJumpMode>();
    currentId = input<number | null>(null);
    disabled = input(false);

    jump = output<number>();
    // Đi tới bằng số mà không còn văn bản thứ n (bộ lọc vừa đổi): tổng mới để màn cha cập nhật ô "x / N"
    totalChange = output<number>();

    readonly numberControl = new FormControl<number | null>(null);
    readonly rows = signal<IJumpRow[]>([]);
    readonly page = signal(1);
    readonly listTotal = signal(0);
    readonly isOpen = signal(false);
    readonly isLoadingList = signal(false);
    readonly isJumping = signal(false);

    constructor() {
        super();
        this.numberControl.valueChanges
            .pipe(
                debounceTime(NUMBER_DEBOUNCE_MS),
                filter(() => this.isOpen()),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((value) => {
                if (this.isInRange(value)) this.loadPage(Math.ceil(value! / PAGE_SIZE));
            });
    }

    get totalPages() {
        return Math.max(1, Math.ceil(this.listTotal() / PAGE_SIZE));
    }

    get rangeText() {
        const rows = this.rows();
        if (!rows.length) return `Không có văn bản trong bộ lọc`;
        return `Văn bản ${rows[0].ordinal}–${rows[rows.length - 1].ordinal} trong ${this.listTotal()}`;
    }

    // Tên trạng thái đang lọc (tab danh sách); không lọc trạng thái thì rỗng
    get filterText() {
        const { statusCheck, statusQa, inPool } = this.filter();
        const labels = [
            SUBMISSION_CHECK_STATUSES.find((status) => status.value === statusCheck)?.label,
            SUBMISSION_QA_STATUSES.find((status) => status.value === statusQa)?.label,
            inPool ? 'Về pool' : undefined,
        ].filter(Boolean);
        return labels.length ? ` · bộ lọc ${labels.join(', ')}` : '';
    }

    get canGo() {
        return this.isInRange(this.numberControl.value) && !this.isJumping() && !this.disabled();
    }

    // Bấm ô hoặc Ctrl + G: đang mở thì đóng
    toggle(event?: Event) {
        if (this.disabled() && !this.isOpen()) return;
        this._popover().toggle(event ?? new Event('click'), this._trigger().nativeElement);
    }

    onShow() {
        this.isOpen.set(true);
        const position = this.position();
        this.numberControl.setValue(position, { emitEvent: false });
        this.loadPage(position ? Math.ceil(position / PAGE_SIZE) : 1);
        setTimeout(() => {
            const input = this._numberInput()?.nativeElement.querySelector('input');
            input?.focus();
            input?.select();
        });
    }

    onHide() {
        this.isOpen.set(false);
    }

    turnPage(step: number) {
        const page = this.page() + step;
        if (page < 1 || page > this.totalPages || this.isLoadingList()) return;
        this.loadPage(page);
    }

    selectRow(row: IJumpRow) {
        if (this.disabled()) return;
        this._popover().hide();
        this.jump.emit(row.id);
    }

    // Đi tới bằng số: lấy Id dòng thứ n bằng paging 1 dòng / trang
    go() {
        const ordinal = this.numberControl.value;
        if (!this.canGo) return;
        this.isJumping.set(true);
        this.fetch({ ...this.filter(), pageNumber: ordinal!, pageSize: 1 })
            .pipe(
                finalize(() => this.isJumping.set(false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                const id = res.data.items[0]?.id;
                if (id == null) {
                    this._messageService.add({ closable: true, severity: 'info', detail: `Không còn văn bản thứ ${ordinal} trong bộ lọc`, life: 4000 });
                    this.totalChange.emit(res.data.totalItems);
                    this.loadPage(1);
                    return;
                }
                this._popover().hide();
                this.jump.emit(id);
            });
    }

    private isInRange(value: number | null) {
        const total = this.total() ?? 0;
        return value != null && Number.isInteger(value) && value >= 1 && value <= total;
    }

    private loadPage(page: number) {
        this.isLoadingList.set(true);
        this.fetch({ ...this.filter(), pageNumber: page, pageSize: PAGE_SIZE })
            .pipe(
                finalize(() => this.isLoadingList.set(false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                const statuses = this.mode() === 'qa' ? SUBMISSION_QA_STATUSES : SUBMISSION_CHECK_STATUSES;
                this.page.set(page);
                this.listTotal.set(res.data.totalItems);
                this.rows.set(
                    res.data.items.map((item, index) => ({
                        id: item.id,
                        ordinal: (page - 1) * PAGE_SIZE + index + 1,
                        fileName: item.fileName,
                        location: [withLocationPrefix('Hộp', item.box, ['hộp']), withLocationPrefix('Hồ sơ', item.profileRange, ['hồ sơ', 'hs'])]
                            .filter(Boolean)
                            .join(' › '),
                        status: statuses.find((status) => status.value === (this.mode() === 'qa' ? item.statusQa : item.statusCheck)),
                    })),
                );
            });
    }

    // Màn Nhập liệu dùng paging, màn QA dùng qaPaging (cùng bộ lọc, cùng thứ tự Id)
    private fetch(query: IFindPagingSubmission): Observable<IBaseResponsePaging<Pick<IListSubmission, 'id' | 'fileName' | 'box' | 'profileRange' | 'statusCheck' | 'statusQa'>>> {
        return this.mode() === 'qa' ? this._submissionService.qaPaging(query) : this._submissionService.paging(query);
    }
}
