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
