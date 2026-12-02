export interface IBackgroundTaskDetail {
    id: number;
    kind: string;
    status: number;
    projectId: number | null;
    projectName: string | null;
    documentTypeId: number | null;
    documentTypeName: string | null;
    createdByFullName: string | null;
    attempt: number;
    maxAttempts: number;
    errorMessage: string | null;
    // Chỉ Admin nhận, người khác null
    errorDetail: string | null;
    hangfireJobId: string | null;
    createdDate: string;
    startedDate: string | null;
    finishedDate: string | null;
}
