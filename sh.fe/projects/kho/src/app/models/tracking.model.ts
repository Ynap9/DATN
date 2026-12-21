export interface ITracking {
    type: number;
    typeName: string;
    refId: number;
    code: string | null;
    senderName: string | null;
    organization: string | null;
    status: number;
    statusName: string;
    step: number;
    stepName: string;
    submittedDate: string | null;
    deadline: string;
    dueState: number;
    // Ngày làm việc: dương là còn, âm là quá, 0 là hết hạn hôm nay
    remainingDays: number;
}

export interface IFindPagingTracking {
    pageNumber: number;
    pageSize: number;
    keyword?: string;
    type?: number;
    status?: number;
    dueState?: number;
    fromDate?: string;
    toDate?: string;
}
