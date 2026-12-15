import { IBaseRequestPaging } from '@app/ui';

export interface IAssignmentHolder {
    userId: string;
    fullName: string | null;
    documentCount: number;
}

// Một nút cây: cấp hộp có profileRange = null; box / profileRange "" = văn bản thiếu hộp / hồ sơ
export interface IAssignmentNode {
    box: string;
    profileRange: string | null;
    total: number;
    assigned: number;
    unassigned: number;
    // Văn bản về pool (bị trả, không còn người nhập giữ), nằm trong unassigned; chế độ QA luôn 0
    inPool: number;
    checked: number;
    returned: number;
    qaPassed: number;
    notChecked: number;
    ownerUserId: string | null;
    ownerFullName: string | null;
    // holders chỉ ≤ 5 người, holderCount là tổng
    holderCount: number;
    holders: IAssignmentHolder[];
}

export interface IFindAssignmentTree extends IBaseRequestPaging {
    role: string;
    onlyUnassigned?: boolean;
    holderUserId?: string;
}

export interface IFindAssignmentProfiles extends IFindAssignmentTree {
    box: string;
}

// profileRange null = cả hộp (BE tự bung ra mọi hồ sơ)
export interface IAssignmentItem {
    box: string;
    profileRange: string | null;
}

export interface IAssignmentRequest {
    role: string;
    assigneeUserId: string;
    items: IAssignmentItem[];
}

export interface IAssignmentConflict {
    box: string;
    profileRange: string;
    holderUserId: string;
    holderFullName: string | null;
    documentCount: number;
    // true = xung đột vì người khác đang phụ trách nút (QA)
    isOwner: boolean;
}

export interface IAssignmentPreview {
    role: string;
    totalDocuments: number;
    newDocuments: number;
    alreadyHeldDocuments: number;
    conflictDocuments: number;
    laterDocuments: number;
    sameAsEntryDocuments: number;
    returnedToSameDocuments: number;
    conflicts: IAssignmentConflict[];
    normalizedItems: IAssignmentItem[];
    emptyItems: IAssignmentItem[];
    canSave: boolean;
    blockReasons: string[];
    warnings: string[];
}

export interface IAssignmentTicket {
    id: number;
    role: string;
    projectId: number;
    projectName: string | null;
    documentTypeId: number;
    documentTypeName: string | null;
    assigneeUserId: string;
    assigneeFullName: string | null;
    status: number;
    documentCount: number;
    createdBy: string | null;
    createdByFullName: string | null;
    createdDate: string | null;
    doneAt: string | null;
    items: IAssignmentItem[];
    total: number;
    checked: number;
    returned: number;
    qaPassed: number;
}

export interface IFindAssignmentTicket extends IBaseRequestPaging {
    role: string;
    assigneeUserId?: string;
    status?: number;
}

// Gửi đúng một trong hai: ticketId, hoặc assigneeUserId + items
export interface IRevokeAssignment {
    ticketId?: number;
    assigneeUserId?: string;
    items?: IAssignmentItem[];
}

export interface ITransferAssignment {
    fromUserId: string;
    toUserId: string;
    ticketId?: number;
    items?: IAssignmentItem[];
}

// items bỏ trống = cả phụ trách
export interface IRevokeQaOwnership {
    ticketId: number;
    items?: IAssignmentItem[];
}

export interface ITransferQaOwnership {
    ticketId: number;
    toUserId: string;
    items?: IAssignmentItem[];
}

export interface IAssignmentChangeResult {
    affectedDocuments: number;
    cancelledTicketIds: number[];
    doneTicketIds: number[];
    // Phiếu nhận khi chuyển (QA gộp vào phụ trách sẵn có của người nhận); null khi thu hồi
    newTicket: IAssignmentTicket | null;
}

// Chia nhiều người: văn bản chưa giao của cặp (Data) / đã kiểm chưa có QA (QA); inPoolDocuments chỉ Data
export interface IBulkAssignmentSummary {
    role: string;
    availableDocuments: number;
    availableBoxes: number;
    availableProfiles: number;
    inPoolDocuments: number;
    canUseBox: boolean;
    canUseProfile: boolean;
}

// quantity chỉ gửi ở cách chia MANUAL: số đơn vị (văn bản / hộp / hồ sơ)
export interface IBulkAssignee {
    userId: string;
    quantity?: number;
}

// previewToken chỉ gửi khi Giao: mã của lần xem trước, BE tính lại khác mã → 827
export interface IBulkAssignmentRequest {
    role: string;
    unit: string;
    mode: string;
    assignees: IBulkAssignee[];
    previewToken?: string;
}

// rangeLabel null = người không nhận gì; existingActiveTicketId (Data) / qaBatchLabel (QA)
// 3 trường năng suất chỉ có giá trị ở cách chia Theo tiến độ; NONE thì documentsPerDay / expectedFinishDays null
export interface IBulkAssignmentPerson {
    userId: string;
    fullName: string | null;
    documents: number;
    boxes: number;
    profiles: number;
    units: number;
    rangeLabel: string | null;
    existingActiveTicketId: number | null;
    qaBatchLabel: string | null;
    overLimit: boolean;
    documentsPerDay: number | null;
    speedSource: string | null;
    expectedFinishDays: number | null;
}

export interface IBulkAssignmentPreview extends IBulkAssignmentSummary {
    persons: IBulkAssignmentPerson[];
    unassignedDocuments: number;
    skippedSameAsEntry: number;
    canSave: boolean;
    blockReasons: string[];
    warnings: string[];
    previewToken: string;
}

export interface IBulkAssignedPerson {
    userId: string;
    fullName: string | null;
    documents: number;
    assignmentTicketId: number | null;
    qaTicketIds: number[];
}

export interface IBulkAssignmentResult {
    role: string;
    assignedDocuments: number;
    unassignedDocuments: number;
    assignmentTicketIds: number[];
    qaTicketIds: number[];
    persons: IBulkAssignedPerson[];
}

// Phiếu của tôi: kind Data = phiếu nhập liệu, QA = đợt QA; includeFinished thêm phiếu đã xong
export interface IFindMyAssignment extends IBaseRequestPaging {
    kind?: string;
    projectId?: number;
    documentTypeId?: number;
    includeFinished?: boolean;
}

export interface IGetListMyAssignment {
    kind: string;
    ticketId: number;
    projectId: number;
    projectName: string | null;
    documentTypeId: number;
    documentTypeName: string | null;
    status: string;
    documentCount: number;
    total: number;
    checked: number;
    returned: number;
    qaPassed: number;
    createdDate: string | null;
}
