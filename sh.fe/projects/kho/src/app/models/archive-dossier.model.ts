import { IBaseRequestPaging } from '@app/ui';

export interface IArchiveTree {
    pendingDuplicateCount: number;
    fonds: IArchiveTreeFonds[];
}

export interface IArchiveTreeFonds {
    id: number;
    code: string;
    name: string;
    status: number;
    // Số hồ sơ Đang lưu, đã cộng dồn nhóm con
    dossierCount: number;
    groups: IArchiveTreeGroup[];
}

export interface IArchiveTreeGroup {
    id: number;
    parentId: number | null;
    level: number;
    number: string | null;
    name: string;
    isSystem: boolean;
    hasChildren: boolean;
    dossierCount: number;
}

export interface IFindPagingArchiveDossier extends IBaseRequestPaging {
    fondsId?: number;
    // Nhóm cha lấy cả hồ sơ nhóm con
    groupId?: number;
    mode?: string;
    maintenance?: string;
    // Không gửi thì BE lấy Đang lưu
    status?: number;
    publishLevel?: number;
}

export interface IArchiveDossier {
    id: number;
    fileCode: string;
    title: string;
    fondsId: number;
    fondsCode: string;
    groupId: number;
    fromYear: number | null;
    toYear: number | null;
    documentCount: number;
    numberOfPage: number;
    maintenance: string;
    maintenanceName: string | null;
    expiryYear: number | null;
    mode: string;
    modeName: string | null;
    status: number;
    statusName: string;
    aipOutdated: boolean;
    publishLevel: number;
    publishLevelName: string;
}

export interface IArchiveDossierDetail {
    id: number;
    fondsId: number;
    fondsCode: string;
    fondsName: string;
    groupId: number;
    groupPath: { id: number; name: string }[];
    fileCode: string;
    kind: number;
    kindName: string;
    title: string;
    mode: string;
    modeName: string | null;
    maintenance: string;
    maintenanceName: string | null;
    expiryYear: number | null;
    status: number;
    statusName: string;
    aipOutdated: boolean;
    publishLevel: number;
    publishLevelName: string;
    sipObjid: string | null;
    aipBuiltDate: string | null;
    // null là gói AIP chưa được niêm phong bằng dấu thời gian
    aipSealedDate: string | null;
    duplicateOfId: number | null;
    decisionNote: string | null;
    accessionId: number;
    accessionNo: number | null;
    agencyName: string;
    documentCount: number;
    // Số lần sửa + khôi phục; nhãn tab Lịch sử sửa đếm cả chuyển nhóm
    editCount: number;
    editLogCount: number;
    lastEditDate: string | null;
    lastEditByName: string | null;
    // Trường đặc tả theo loại hồ sơ, đúng thứ tự cấu hình
    fields: IArchiveDossierField[];
}

export interface IArchiveDossierField {
    code: string;
    label: string;
    dataType: number;
    codeGroup: string | null;
    allowMultipleValues: boolean;
    maxLength: number | null;
    value: string | null;
    // Tên của mã khi trường là danh mục
    valueName: string | null;
    // Danh sách mã cho ô chọn khi sửa
    codes: { code: string; name: string }[];
}

export interface IArchiveDossierDocument {
    id: number;
    docId: string;
    orderNo: number;
    subject: string | null;
    issuedDate: string | null;
    numberOfPage: string | null;
    fileName: string;
    fileSize: number;
    sha256: string;
    warning: string | null;
}

export interface IArchiveFileUrl {
    url: string;
    fileName: string;
}

export interface IArchiveDuplicate {
    new: IArchiveDuplicateSide;
    // Hồ sơ cũ đã bị xoá / đổi thì null
    old: IArchiveDuplicateSide | null;
    // DUPLICATE_COMPARE_RESULTS; null khi hồ sơ cũ không còn
    compareResult: number | null;
    compareResultName: string | null;
    // RECORDSTATUS gói khai, NEW khi gói không khai
    recordStatus: string;
    // DUPLICATE_DECISION gợi ý; null khi hồ sơ cũ không còn hoặc đã quyết
    suggestedDecision: number | null;
    // Còn chờ quyết: Chờ xử lý trùng, hoặc hồ sơ thu nộp Chờ duyệt chưa ghi lựa chọn
    undecided: boolean;
    // Mã hồ sơ mới nếu chọn Thêm phụ tố (tính lúc xem)
    suffixFileCode: string | null;
}

export interface IArchiveDuplicateSide {
    dossierId: number;
    fileCode: string;
    title: string;
    status: number;
    statusName: string;
    fondsCode: string;
    publishLevel: number;
    accessionNo: number | null;
    accessionDate: string | null;
    documentCount: number;
    totalPage: number;
    documents: IArchiveDuplicateDocument[];
}

export interface IArchiveDuplicateDocument {
    id: number;
    orderNo: number;
    docIdSuffix: string;
    docId: string;
    subject: string | null;
    issuedDate: string | null;
    numberOfPage: string | null;
    sha256: string;
    // Cùng tệp với bên kia, tính cả phiên bản trước khi ký lại / gia hạn
    isSameFile: boolean;
    isDifferent: boolean;
}

export interface IDecideArchiveDuplicate {
    // DUPLICATE_DECISION
    decision: number;
    reason: string;
}
