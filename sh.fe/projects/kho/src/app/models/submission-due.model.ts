import { IBaseRequestPaging } from '@app/ui';

export interface IFindPagingSubmissionDue extends IBaseRequestPaging {
    status?: number;
}

// Một cơ quan nộp: năm tài liệu cần nộp tiếp và hạn nộp vào lưu trữ lịch sử
export interface IViewSubmissionDue {
    agencyId: number;
    agencyCode: string;
    agencyName: string;
    lastArchiveYear?: number;
    lastRegistrationCode?: string;
    dueYear: number;
    deadline: string;
    status: number;
    statusName: string;
    lastDueRemindedDate?: string;
}
