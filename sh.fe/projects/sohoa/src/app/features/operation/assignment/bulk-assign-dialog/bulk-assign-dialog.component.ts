import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { AppMultiSelectComponent, AppSelectComponent, BaseComponent, IBaseResponse, SharedImports } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { catchError, debounceTime, finalize, forkJoin, map, of, Subject, switchMap } from 'rxjs';
import { IBulkAssignmentPerson, IBulkAssignmentPreview, IBulkAssignmentRequest, IBulkAssignmentSummary } from '@/models/assignment.model';
import { IViewProjectMember } from '@/models/project-member.model';
import { PairImportStore } from '@/core/realtime/pair-import.store';
import { AssignmentService } from '@/services/assignment.service';
import { ProjectMemberService } from '@/services/project-member.service';
import { SharedService } from '@/services/shared.service';
import { StaffGroupService } from '@/services/staff-group.service';
import {
    ASSIGNMENT_ERROR_CODE,
    ASSIGNMENT_ROLE,
    BULK_ASSIGNEES_MAX,
    BULK_DATA_TICKET_MAX_DOCUMENTS,
    BULK_LIST_PAGE_SIZE,
    BULK_MODE,
    BULK_MODE_OPTIONS,
    BULK_PERSON_COLOR_COUNT,
    BULK_PREVIEW_DEBOUNCE_MS,
    BULK_SPEED_ESTIMATED_LABEL,
    BULK_SPEED_MEDIAN_TITLE,
    BULK_SPEED_SOURCE,
    BULK_SPLIT_LABEL_MIN_PERCENT,
    BULK_UNIT,
    BULK_UNIT_NAMES,
    BULK_UNIT_OPTIONS,
    BulkMode,
    BulkUnit,
} from '@/shared/constants/assignment.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { ASSIGN_DIALOG_RESULT, IBulkAssignDialogData, watchPairImporting } from '../assignment-cells';

interface IMemberOption {
    userId: string;
    label: string;
}

// Một dòng bảng xem trước: theo thứ tự chip; person null khi BE chưa trả phương án cho người này
interface IBulkRow {
    userId: string;
    name: string;
    colorClass: string;
    person: IBulkAssignmentPerson | null;
}

interface ISplitSegment {
    label: string;
    title: string;
    percent: number;
    colorClass: string;
}

// Avatar / thanh tỉ lệ lấy chữ cái đầu và tên gọi (chữ cuối) của họ tên
const toInitial = (name: string) => name.trim().charAt(0).toUpperCase();
const toShortName = (name: string) => name.trim().split(/\s+/).pop() ?? name;

@Component({
    selector: 'app-bulk-assign-dialog',
    imports: [SharedImports, AppMultiSelectComponent, AppSelectComponent],
    templateUrl: './bulk-assign-dialog.component.html',
    styleUrl: './bulk-assign-dialog.component.scss',
})
export class BulkAssignDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _data: IBulkAssignDialogData = inject(DynamicDialogConfig).data;
    private readonly _assignmentService = inject(AssignmentService);
    private readonly _projectMemberService = inject(ProjectMemberService);
    private readonly _staffGroupService = inject(StaffGroupService);
    private readonly _destroyRef = inject(DestroyRef);
    private readonly _previewTrigger = new Subject<void>();

    readonly pair = this._data.pair;
    readonly role = this._data.role;
    readonly isQa = this.role === ASSIGNMENT_ROLE.QA;
    readonly subtitle = `${this.isQa ? 'QA' : 'Nhập liệu'} · ${this.pair.projectName} · ${this.pair.documentTypeName}`;
    readonly UNIT = BULK_UNIT;
    readonly SPLIT_LABEL_MIN_PERCENT = BULK_SPLIT_LABEL_MIN_PERCENT;
    readonly unitOptions = BULK_UNIT_OPTIONS;
    // BE chỉ nhận Theo tiến độ cho Nhập liệu
    readonly modeOptions = this.isQa ? BULK_MODE_OPTIONS.filter((option) => option.value !== BULK_MODE.BY_PROGRESS) : BULK_MODE_OPTIONS;
    readonly assigneesMax = BULK_ASSIGNEES_MAX;
    readonly ticketMax = BULK_DATA_TICKET_MAX_DOCUMENTS;
    readonly SPEED_SOURCE = BULK_SPEED_SOURCE;
    readonly speedMedianTitle = BULK_SPEED_MEDIAN_TITLE;
    readonly speedEstimatedLabel = BULK_SPEED_ESTIMATED_LABEL;
    readonly toInitial = toInitial;
    readonly formatNumber = (value: number) => value.toLocaleString('vi-VN');
    readonly formatDecimal = (value: number) => value.toLocaleString('vi-VN', { maximumFractionDigits: 1 });
    readonly canPickGroup = inject(SharedService).isGranted(PermissionConstants.FUNCTION_STAFF_GROUP_MANAGE);
    readonly userIds = new FormControl<string[]>([], { nonNullable: true });
    readonly staffGroupId = new FormControl<number | null>(null);

    summary: IBulkAssignmentSummary = this._data.summary;
    members: IMemberOption[] = [];
    staffGroups: { id: number; label: string }[] = [];
    unit: BulkUnit = BULK_UNIT.DOCUMENT;
    mode: BulkMode = this.isQa ? BULK_MODE.EVEN : BULK_MODE.BY_PROGRESS;
    // Nhập tay: số đơn vị theo người, giữ khi đổi người / đổi cách chia
    quantities: Record<string, number> = {};
    rows: IBulkRow[] = [];
    preview: IBulkAssignmentPreview | null = null;
    // Lỗi xem trước (vd. nhập tay quá số đơn vị) hiện dưới bảng, không toast mỗi lần gõ
    previewError = '';
    previewing = false;
    assigning = false;
    isPairImporting = false;

    get isManual() {
        return this.mode === BULK_MODE.MANUAL;
    }

    // Bảng thêm 2 cột Năng suất / Dự kiến xong
    get isByProgress() {
        return this.mode === BULK_MODE.BY_PROGRESS && !this.isQa;
    }

    // Link Thêm tất cả: ẩn khi chưa tải được ai, xong khi đã chọn hết hoặc đã đủ trần người mỗi lượt
    get addAllState(): 'none' | 'done' | 'add' {
        if (!this.members.length) return 'none';
        const selected = this.userIds.value;
        if (selected.length >= this.assigneesMax || this.members.every((member) => selected.includes(member.userId))) return 'done';
        return 'add';
    }

    get unitName() {
        return BULK_UNIT_NAMES[this.unit];
    }

    get unitHint() {
        if (!this.summary.canUseBox && !this.summary.canUseProfile) return 'Metadata này chưa có hộp / hồ sơ.';
        return this.unitOptions.find((option) => option.value === this.unit)!.hint;
    }

    get modeHint() {
        return this.modeOptions.find((option) => option.value === this.mode)!.hint.replace('{unit}', this.unitName);
    }

    // Dải số đầu dialog: ô đầu tô cam; ô cuối QA là số người đang chọn
    get stats() {
        const summary = this.summary;
        const last = this.isQa ? { label: 'QA được chọn', value: this.userIds.value.length } : { label: 'Về pool', value: summary.inPoolDocuments };
        return [
            { label: this.isQa ? 'Đã kiểm chưa có QA' : 'Văn bản chưa giao', value: summary.availableDocuments, accent: true },
            { label: 'Hộp', value: summary.availableBoxes, accent: false },
            { label: 'Hồ sơ', value: summary.availableProfiles, accent: false },
            { ...last, accent: false },
        ];
    }

    // Số người có văn bản trong phương án = số phiếu sẽ tạo
    get receiverCount() {
        return this.preview?.persons.filter((person) => person.documents > 0).length ?? 0;
    }

    get assignedDocuments() {
        return this.preview?.persons.reduce((sum, person) => sum + person.documents, 0) ?? 0;
    }

    // Góc phải bước 4: vượt trần → đỏ, còn chưa giao → cam, đủ → xanh
    get previewStatus(): { tone: 'ok' | 'warn' | 'err'; text: string } | null {
        const preview = this.preview;
        if (!preview || !this.rows.length) return null;
        if (preview.persons.some((person) => person.overLimit)) {
            return { tone: 'err', text: `Vượt ${this.ticketMax.toLocaleString('vi-VN')} văn bản / phiếu` };
        }
        if (preview.unassignedDocuments > 0) {
            return { tone: 'warn', text: `Còn ${preview.unassignedDocuments.toLocaleString('vi-VN')} văn bản chưa giao` };
        }
        if (preview.canSave) return { tone: 'ok', text: `Đã chia đủ ${this.assignedDocuments.toLocaleString('vi-VN')} văn bản` };
        return null;
    }

    // Thanh tỉ lệ theo số văn bản trên tổng đem chia; phần chưa giao là đoạn sọc cuối
    get splitSegments(): ISplitSegment[] {
        const preview = this.preview;
        if (!preview?.availableDocuments) return [];
        const total = preview.availableDocuments;
        const segments: ISplitSegment[] = this.rows
            .filter((row) => (row.person?.documents ?? 0) > 0)
            .map((row) => {
                const documents = row.person!.documents.toLocaleString('vi-VN');
                return { label: `${toShortName(row.name)} · ${documents}`, title: `${row.name} · ${documents}`, percent: (row.person!.documents / total) * 100, colorClass: row.colorClass };
            });
        if (preview.unassignedDocuments > 0) {
            const documents = preview.unassignedDocuments.toLocaleString('vi-VN');
            segments.push({ label: `Chưa giao · ${documents}`, title: `Chưa giao · ${documents}`, percent: (preview.unassignedDocuments / total) * 100, colorClass: 'bulk-split-unassigned' });
        }
        return segments;
    }

    // Cảnh báo cam dưới bảng: câu của BE + người đang có phiếu cũ
    get warnings() {
        const existing = this.rows
            .filter((row) => row.person?.existingActiveTicketId && row.person.documents > 0)
            .map((row) => `${row.name} đang có phiếu #${row.person!.existingActiveTicketId}. Phiếu mới tạo riêng, phiếu cũ giữ nguyên.`);
        return [...(this.preview?.warnings ?? []), ...existing];
    }

    get canAssign() {
        return !!this.preview?.canSave && this.receiverCount > 0 && !this.previewing && !this.assigning && !this.isPairImporting;
    }

    get assignLabel() {
        return this.isQa ? `Giao cho ${this.receiverCount} QA` : `Giao ${this.receiverCount} phiếu`;
    }

    constructor() {
        super();
        watchPairImporting(inject(PairImportStore), this.pair)
            .pipe(takeUntilDestroyed())
            .subscribe((isImporting) => (this.isPairImporting = isImporting));
    }

    override ngOnInit(): void {
        // Mỗi lần đổi bước 1–3 / ô nhập: chờ 400ms rồi xem trước, lần gọi cũ chưa xong thì huỷ
        this._previewTrigger
            .pipe(
                debounceTime(BULK_PREVIEW_DEBOUNCE_MS),
                switchMap(() => {
                    const request = this.buildRequest();
                    if (!request.assignees.length) return of(null);
                    return this._assignmentService.previewBulk(this.pair.projectId, this.pair.documentTypeId, request).pipe(catchError(() => of(null)));
                }),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                this.previewing = false;
                if (!res) {
                    this.preview = null;
                    this.syncRows();
                    return;
                }
                if (!this.isResponseSucceed(res, false)) return this.handlePreviewError(res);
                this.previewError = '';
                this.preview = res.data;
                this.summary = res.data;
                this.syncRows();
            });
        this.userIds.valueChanges.pipe(takeUntilDestroyed(this._destroyRef)).subscribe(() => this.onSelectionChange());
        this.staffGroupId.valueChanges.pipe(takeUntilDestroyed(this._destroyRef)).subscribe((id) => id && this.addStaffGroup(id));
        this.loadMembers();
        this.loadStaffGroups();
    }

    selectUnit(unit: BulkUnit) {
        if (unit === this.unit || !this.isUnitEnabled(unit)) return;
        this.unit = unit;
        // Số nhập tay tính theo đơn vị cũ không còn nghĩa
        this.quantities = {};
        this.schedulePreview();
    }

    isUnitEnabled(unit: BulkUnit) {
        if (unit === BULK_UNIT.BOX) return this.summary.canUseBox;
        if (unit === BULK_UNIT.PROFILE) return this.summary.canUseProfile;
        return true;
    }

    // Sang nhập tay: điền sẵn số đơn vị của phương án đang xem để người dùng sửa từ đó
    selectMode(mode: BulkMode) {
        if (mode === this.mode) return;
        this.mode = mode;
        if (mode === BULK_MODE.MANUAL) {
            this.rows.forEach((row) => (this.quantities[row.userId] ??= row.person?.units ?? 0));
        }
        this.schedulePreview();
    }

    onQuantityChange(userId: string, value: number | null) {
        this.quantities[userId] = Math.max(0, Math.floor(value ?? 0));
        this.schedulePreview();
    }

    // Thêm mọi thành viên chưa chọn theo thứ tự danh sách, giữ người đã chọn ở đầu, không quá 50 người
    addAllMembers() {
        const selected = this.userIds.value;
        const added = this.members.map((member) => member.userId).filter((userId) => !selected.includes(userId));
        const room = this.assigneesMax - selected.length;
        if (added.length > room) {
            this.messageWarning(`Tối đa ${this.assigneesMax} người mỗi lượt, chỉ thêm ${room} người đầu`);
        }
        this.userIds.setValue([...selected, ...added.slice(0, room)]);
    }

    removePerson(userId: string) {
        this.userIds.setValue(this.userIds.value.filter((id) => id !== userId));
    }

    assign() {
        if (!this.canAssign) return;
        const receiverCount = this.receiverCount;
        this.assigning = true;
        this._assignmentService
            .assignBulk(this.pair.projectId, this.pair.documentTypeId, { ...this.buildRequest(), previewToken: this.preview!.previewToken })
            .pipe(
                finalize(() => (this.assigning = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, false)) {
                    this.messageSuccess(`Đã giao ${receiverCount} phiếu`);
                    this._ref.close(ASSIGN_DIALOG_RESULT.ASSIGNED);
                    return;
                }
                if (res.code === ASSIGNMENT_ERROR_CODE.OPERATION_ERROR_BULK_PLAN_CHANGED) {
                    // Người khác vừa giao chen: xem lại phương án mới, giữ nguyên lựa chọn
                    this.messageWarning(res.message);
                    this.schedulePreview();
                    return;
                }
                this.messageError(res.message);
                this.closeOnAccessError(res);
            });
    }

    close() {
        this._ref.close();
    }

    private onSelectionChange() {
        const selected = new Set(this.userIds.value);
        Object.keys(this.quantities)
            .filter((userId) => !selected.has(userId))
            .forEach((userId) => delete this.quantities[userId]);
        this.syncRows();
        this.schedulePreview();
    }

    private schedulePreview() {
        this.previewing = !!this.userIds.value.length;
        this._previewTrigger.next();
    }

    // Dòng bảng theo thứ tự chip (= thứ tự chia), ghép số của lần xem trước gần nhất; màu theo vị trí
    private syncRows() {
        const persons = new Map(this.preview?.persons.map((person) => [person.userId, person]));
        const labels = new Map(this.members.map((member) => [member.userId, member.label]));
        this.rows = this.userIds.value.map((userId, index) => {
            const person = persons.get(userId) ?? null;
            const name = person?.fullName || labels.get(userId) || userId;
            return { userId, name, colorClass: `bulk-person-${(index % BULK_PERSON_COLOR_COUNT) + 1}`, person };
        });
    }

    private buildRequest(): IBulkAssignmentRequest {
        return {
            role: this.role,
            unit: this.unit,
            mode: this.mode,
            assignees: this.userIds.value.map((userId) => (this.isManual ? { userId, quantity: this.quantities[userId] ?? 0 } : { userId })),
        };
    }

    // Lỗi xem trước: mất quyền / dự án đóng / người không còn hợp lệ → đóng và tải lại; lỗi khác hiện dưới bảng
    private handlePreviewError(res: IBaseResponse) {
        if (this.closeOnAccessError(res)) {
            this.messageError(res.message);
            return;
        }
        this.previewError = res.message;
    }

    private closeOnAccessError(res: IBaseResponse) {
        const code = res.code;
        if (code === ASSIGNMENT_ERROR_CODE.OPERATION_ERROR_PROJECT_CLOSED || code === ASSIGNMENT_ERROR_CODE.OPERATION_ERROR_NOT_PROJECT_LEADER) {
            this._ref.close(ASSIGN_DIALOG_RESULT.RELOAD_PAIRS);
            return true;
        }
        if (code === ASSIGNMENT_ERROR_CODE.OPERATION_ERROR_ASSIGNEE_NOT_MEMBER || code === ASSIGNMENT_ERROR_CODE.OPERATION_ERROR_LEADER_FORBIDDEN_TARGET) {
            this._ref.close(ASSIGN_DIALOG_RESULT.RELOAD_MEMBERS);
            return true;
        }
        return false;
    }

    // Thêm thành viên của nhóm đang có trong danh sách người chọn được, bỏ người đã chọn, không quá 50 người
    private addStaffGroup(staffGroupId: number) {
        this._staffGroupService
            .findById(staffGroupId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                this.staffGroupId.setValue(null, { emitEvent: false });
                if (!this.isResponseSucceed(res)) return;
                const valid = new Set(this.members.map((member) => member.userId));
                const selected = this.userIds.value;
                const added = res.data.members.map((member) => member.userId).filter((userId) => valid.has(userId) && !selected.includes(userId));
                const room = this.assigneesMax - selected.length;
                if (!added.length) {
                    this.messageWarning('Nhóm không còn thành viên hợp lệ nào chưa chọn');
                    return;
                }
                if (added.length > room) {
                    this.messageWarning(`Tối đa ${this.assigneesMax} người mỗi lượt, chỉ thêm ${room} người đầu của nhóm`);
                }
                this.userIds.setValue([...selected, ...added.slice(0, room)]);
            });
    }

    // Người đúng vai trò, đang hoạt động của cặp. Quá 200 người thì tải thêm các trang sau
    private loadMembers() {
        const { projectId, documentTypeId } = this.pair;
        const findPage = (pageNumber: number) =>
            this._projectMemberService.findPaging(projectId, { documentTypeId, role: this.role, isActive: true, pageNumber, pageSize: BULK_LIST_PAGE_SIZE });
        findPage(1)
            .pipe(
                switchMap((first) => {
                    if (first.status !== 1 || first.data.totalItems <= BULK_LIST_PAGE_SIZE) return of([first]);
                    const pageCount = Math.ceil(first.data.totalItems / BULK_LIST_PAGE_SIZE);
                    const rest = Array.from({ length: pageCount - 1 }, (_, index) => findPage(index + 2));
                    return forkJoin(rest).pipe(map((pages) => [first, ...pages]));
                }),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((pages) => {
                const failed = pages.find((page) => !this.isResponseSucceed(page));
                if (failed) return;
                this.members = pages
                    .flatMap((page) => page.data.items)
                    .map((member: IViewProjectMember) => ({ userId: member.userId, label: member.fullName || member.userName }));
                this.syncRows();
            });
    }

    // Nhóm cùng vai trò của tab (BE tự giới hạn Leader chỉ nhóm mình)
    private loadStaffGroups() {
        if (!this.canPickGroup) return;
        this._staffGroupService
            .findPaging({ role: this.role, pageNumber: 1, pageSize: BULK_LIST_PAGE_SIZE })
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.staffGroups = res.data.items.map((group) => ({ id: group.id, label: `${group.name} (${group.memberCount} người)` }));
            });
    }
}
