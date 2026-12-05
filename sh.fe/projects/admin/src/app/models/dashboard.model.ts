import { IBaseRequestPaging, IBaseResponsePagingData } from '@/shared/models/request-paging.base.models';

export interface IFindDashboard {
    fromDate: string;
    toDate: string;
}

export interface IViewDashboardDocuments {
    total: number;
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
