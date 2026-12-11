import { IBaseRequestPaging, IBaseResponsePagingData } from '@/shared/models/request-paging.base.models';

export interface IFindDashboard {
    fromDate: string;
    toDate: string;
}

export interface IViewDashboardDocuments {
    total: number;
    checked: number;
    notChecked: number;
    returned: number;
    returnedHeld: number;
    returnedPool: number;
    qaPassed: number;
    waitingQa: number;
    checkedNoQa: number;
}

// etaDays null = trong kỳ chưa kiểm được văn bản nào, hoặc đã kiểm hết
export interface IViewDashboardProgress {
    percent: number;
    deltaPoints: number;
    // Số văn bản có lần kiểm xong cuối rơi vào kỳ; trung bình chia cho số ngày lịch của kỳ
    checkedInPeriod: number;
    averagePerDay: number;
    etaDays: number | null;
}

// cumulative* chỉ trang Admin có, trang khác trả null
export interface IGetListDashboardDay {
    date: string;
    checkedCount: number;
    qaPassedCount: number;
    firstReviewCount: number;
    firstPassCount: number;
    cumulativeChecked: number | null;
    cumulativeQaPassed: number | null;
}

export interface IViewDashboardFirstPass {
    firstReviewCount: number;
    firstPassCount: number;
    rate: number | null;
    deltaPoints: number | null;
}

// companyAmount null = không thành viên nào có giá công ty
export interface IViewDashboardAdminMoney {
    actualAmount: number;
    companyAmount: number | null;
}

export interface IGetListDashboardEntryUser {
    userId: string;
    userName: string | null;
    fullName: string | null;
    documentCount: number;
}

export interface IViewDashboardOverdue {
    count: number;
    maxOverdueDays: number | null;
}

export interface IViewDashboardWarning {
    count: number;
    minDaysLeft: number | null;
}

export interface IViewAdminDashboardAlerts {
    overdueProjects: IViewDashboardOverdue;
    warningProjects: IViewDashboardWarning;
    failedTasksToday: number;
    poolDocuments: number;
}

export interface IViewAdminDashboard {
    fromDate: string;
    toDate: string;
    documents: IViewDashboardDocuments;
    progress: IViewDashboardProgress;
    days: IGetListDashboardDay[];
    firstPass: IViewDashboardFirstPass;
    money: IViewDashboardAdminMoney;
    topEntryUsers: IGetListDashboardEntryUser[];
    alerts: IViewAdminDashboardAlerts;
    aiTokens: IViewDashboardAiTokens;
}

// Token gọi API AI trong kỳ; days đủ mọi ngày của kỳ (ngày không gọi = 0)
export interface IViewDashboardAiTokens {
    inputTokens: number;
    outputTokens: number;
    totalTokens: number;
    calls: number;
    readCount: number;
    days: IGetListDashboardAiTokenDay[];
    models: IGetListDashboardAiTokenModel[];
}

export interface IGetListDashboardAiTokenDay {
    date: string;
    inputTokens: number;
    outputTokens: number;
    calls: number;
}

export interface IGetListDashboardAiTokenModel {
    aiModelId: number;
    modelName: string;
    providerName: string | null;
    inputTokens: number;
    outputTokens: number;
    calls: number;
    readCount: number;
}

export interface IFindCostProjects extends IBaseRequestPaging {
    statuses?: number[];
}

export interface IFindCostUsers extends IBaseRequestPaging {
    role?: string;
    projectId?: number;
}

export interface IViewCostMoney {
    actualAmount: number;
    // null khi không dòng nào có giá công ty
    companyAmount: number | null;
    difference: number | null;
}

export interface IViewCostSummary extends IViewCostMoney {
    totalDocuments: number;
    checkedDocuments: number;
}

export interface IViewCostProjectSummary extends IViewCostMoney {
    totalDocuments: number;
    // null khi không dự án nào trong bộ lọc bật QA
    qaPassedDocuments: number | null;
}

// Tiền null ở dự án Hết hạn (không tính tiền)
export interface IGetListCostProject {
    projectId: number;
    name: string;
    status: number;
    isQaEnabled: boolean;
    dataMembers: number;
    qaMembers: number;
    totalDocuments: number;
    checkedDocuments: number;
    checkedPercent: number;
    qaPassedDocuments: number | null;
    actualAmount: number | null;
    companyAmount: number | null;
    difference: number | null;
}

export type IViewCostProjectPaging = IBaseResponsePagingData<IGetListCostProject> & {
    summary: IViewCostProjectSummary;
};

// userId null = dòng "Không gắn người" (văn bản Admin kiểm hộ); documentCount của QA là số văn bản đã chấm
export interface IGetListCostProjectRow {
    documentTypeId: number;
    documentTypeName: string;
    userId: string | null;
    userName: string | null;
    fullName: string | null;
    role: string | null;
    isRemoved: boolean;
    documentCount: number;
    quantity: number;
    actualAmount: number | null;
    companyAmount: number | null;
}

export interface IViewCostProject {
    projectId: number;
    name: string;
    status: number;
    isQaEnabled: boolean;
    items: IGetListCostProjectRow[];
    summary: IViewCostMoney;
}

// doneCount: Data = văn bản đã kiểm, QA = văn bản đã chấm
export interface IGetListCostUser {
    userId: string;
    userName: string;
    fullName: string | null;
    role: string;
    projectCount: number;
    heldDocuments: number;
    doneCount: number;
    notDoneDocuments: number;
    actualAmount: number;
    companyAmount: number | null;
    difference: number | null;
}

export type IViewCostUserPaging = IBaseResponsePagingData<IGetListCostUser> & {
    summary: IViewCostMoney;
};

// quantity: Data = ô có dữ liệu, QA = lượt chấm
export interface IGetListCostUserProject {
    projectId: number;
    projectName: string;
    status: number;
    documentTypeId: number;
    documentTypeName: string;
    heldDocuments: number;
    doneCount: number;
    quantity: number;
    actualAmount: number | null;
    companyAmount: number | null;
}

export interface IViewCostUserTotal extends IViewCostMoney {
    heldDocuments: number;
    doneCount: number;
    quantity: number;
}

export interface IViewCostUser {
    userId: string;
    userName: string;
    fullName: string | null;
    role: string;
    items: IGetListCostUserProject[];
    summary: IViewCostUserTotal;
}

export interface IGetListDashboardWrongField {
    documentFieldId: number;
    name: string;
    wrongCount: number;
}

// Một văn bản cụ thể để mở màn Nhập liệu / QA
export interface IViewDashboardSubmissionRef {
    projectId: number;
    documentTypeId: number;
    submissionId: number;
}

// Văn bản lưu / chấm gần nhất còn mở được; workedDate là lúc lưu / chấm
export interface IViewDashboardLatest {
    submissionId: number;
    projectId: number;
    documentTypeId: number;
    fileName: string;
    box: string;
    profileRange: string;
    workedDate: string | null;
}

// Số văn bản kèm cặp dự án · loại văn bản có nhiều nhất; count 0 thì cặp null
export interface IViewDashboardPairCount {
    count: number;
    projectId: number | null;
    documentTypeId: number | null;
}

export interface IFindLeaderDashboard extends IFindDashboard {
    projectId?: number;
}

export interface IGetListDashboardProject {
    id: number;
    name: string;
    isQaEnabled: boolean;
}

// Tiền thực nhận các dòng Nhập liệu / QA của cặp mình là Leader; Leader không thấy giá công ty
export interface IViewDashboardLeaderMoney {
    actualAmount: number;
    memberCount: number;
}

// holdingNotChecked = văn bản đang giữ chưa Đã kiểm
export interface IGetListDashboardMember {
    userId: string;
    userName: string | null;
    fullName: string | null;
    checkedCount: number;
    holdingNotChecked: number;
}

export interface IViewLeaderDashboardAlerts {
    poolDocuments: number;
    unassignedDocuments: number;
    warningProjects: IViewDashboardWarning;
    returnedHeld: number;
}

// projects luôn là mọi dự án trong phạm vi, không phụ thuộc projectId đang lọc
export interface IViewLeaderDashboard {
    fromDate: string;
    toDate: string;
    projects: IGetListDashboardProject[];
    documents: IViewDashboardDocuments;
    progress: IViewDashboardProgress;
    days: IGetListDashboardDay[];
    firstPass: IViewDashboardFirstPass;
    money: IViewDashboardLeaderMoney;
    members: IGetListDashboardMember[];
    topWrongFields: IGetListDashboardWrongField[];
    alerts: IViewLeaderDashboardAlerts;
}

// Tiền thực nhận của mình; quantity = trường tính tiền (Data) / lượt chấm (QA)
export interface IViewDashboardStaffMoney {
    actualAmount: number;
    quantity: number;
}

export interface IViewDashboardToCheck {
    total: number;
    returned: number;
}

export interface IGetListDashboardCheckedDay {
    date: string;
    checkedCount: number;
}

// workingDays = số ngày có văn bản được tính lượt kiểm trong kỳ
export interface IViewDashboardChecked {
    total: number;
    deltaPercent: number | null;
    workingDays: number;
    days: IGetListDashboardCheckedDay[];
}

// returnedTwice: văn bản đang giữ đã bị trả 2 lần, first là văn bản để mở
export interface IViewDataDashboardAlerts {
    returnedTwice: { count: number; first: IViewDashboardSubmissionRef | null };
    returned: IViewDashboardPairCount;
    warningProjects: IViewDashboardWarning;
}

export interface IViewDataDashboard {
    fromDate: string;
    toDate: string;
    latest: IViewDashboardLatest | null;
    toCheck: IViewDashboardToCheck;
    checked: IViewDashboardChecked;
    money: IViewDashboardStaffMoney;
    documents: IViewDashboardDocuments;
    topWrongFields: IGetListDashboardWrongField[];
    alerts: IViewDataDashboardAlerts;
}

// rechecked = từng bị Không đạt, đã sửa và chờ chấm lại
export interface IViewDashboardWaiting {
    total: number;
    rechecked: number;
}

export interface IGetListDashboardReviewDay {
    date: string;
    passedCount: number;
    failedCount: number;
}

export interface IViewDashboardReviews {
    total: number;
    passed: number;
    failed: number;
    passRate: number | null;
    deltaPercent: number | null;
    days: IGetListDashboardReviewDay[];
}

// waiting: đợt QA còn mở cũ nhất và cặp chờ chấm nhiều nhất
export interface IViewQaDashboardAlerts {
    rechecked: number;
    waiting: { count: number; oldestBatchDate: string | null; projectId: number | null; documentTypeId: number | null };
    warningProjects: IViewDashboardWarning;
}

export interface IViewQaDashboard {
    fromDate: string;
    toDate: string;
    latest: IViewDashboardLatest | null;
    waiting: IViewDashboardWaiting;
    reviews: IViewDashboardReviews;
    money: IViewDashboardStaffMoney;
    topWrongFields: IGetListDashboardWrongField[];
    alerts: IViewQaDashboardAlerts;
}
