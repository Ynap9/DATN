import { IBaseRequestPaging } from '@app/ui';

export interface ISearchIndexStatus {
    // SEARCH_INDEX_STATE
    state: number;
    // null khi không đọc được chỉ mục
    dossierCount: number | null;
    pageCount: number | null;
    waitingDossierCount: number;
    // Hàng đợi ngừng chạy từ lúc này; null là bình thường
    blockedSince: string | null;
    ocrPageCount: number;
    // Lượt dựng lại gần nhất
    rebuild: ISearchRebuild | null;
}

export interface ISearchRebuild {
    backgroundTaskId: number;
    // BACKGROUND_TASK_STATUS
    status: number;
    progress: number;
    progressText: string | null;
    errorMessage: string | null;
    createdDate: string;
    finishedDate: string | null;
}

export interface ISearchIndexError {
    dossierId: number;
    fileCode: string | null;
    errorMessage: string | null;
    attempts: number;
    // null khi đã tới lượt thử lại, chờ tác vụ mỗi phút chạy
    lastAttemptDate: string | null;
}

export type IFindPagingSearchIndexError = IBaseRequestPaging;

export interface ISearchIndexPage {
    id: number;
    dossierId: number;
    fileCode: string;
    documentId: number;
    docId: string;
    subject: string | null;
    pageNumber: number;
    text: string;
    // SEARCH_INDEX_SOURCE
    source: number;
    createdDate: string;
}

export interface IFindPagingSearchIndexPage extends IBaseRequestPaging {
    keyword?: string;
    source?: number;
}
