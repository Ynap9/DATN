import { IBaseRequestPaging } from '@app/ui';

export interface IFindPagingBackupRun extends IBaseRequestPaging {
    kind?: number;
    status?: number;
    purged?: boolean;
    fromDate?: string;
    toDate?: string;
}

export interface IBackupRun {
    id: number;
    kind: number;
    kindName: string;
    trigger: number;
    status: number;
    statusName: string;
    backgroundTaskId: number | null;
    startedDate: string;
    finishedDate: string | null;
    objectCount: number;
    totalBytes: number;
    databaseBytes: number | null;
    hasDatabaseFile: boolean;
    databaseFileName: string | null;
    databaseVerified: boolean | null;
    bucket: string | null;
    baseRunId: number | null;
    storageMediumCode: string | null;
    checkNote: string | null;
    errorText: string | null;
    proposedFix: string | null;
    location: string | null;
    result: string | null;
    purgedDate: string | null;
    createdByName: string;
}

// Tệp thiếu / lệch dung lượng trên bộ thứ hai của lượt Không đạt
export interface IBackupRunFileError {
    objectKey: string;
    primarySize: number;
    secondarySize: number | null;
    kind: number;
    kindName: string;
}

export interface IStartBackup {
    kind: number;
    requestId: string;
}

export interface IUpdateBackupRunReport {
    location: string | null;
    proposedFix: string | null;
    result: string | null;
}

export interface IBackupFileUrl {
    fileName: string;
    url: string;
}

export interface IFindPagingBackupIncident extends IBaseRequestPaging {
    status?: number;
    unrestored?: boolean;
    fromDate?: string;
    toDate?: string;
}

export interface ISaveBackupIncident {
    occurredDate: string;
    causeType: number;
    description: string;
    isolation: string | null;
    scope: string | null;
    device: string | null;
    checkResult: string | null;
    result: string | null;
}

export interface IBackupIncident extends ISaveBackupIncident {
    id: number;
    causeTypeName: string;
    restoreRunId: number | null;
    restoreRunName: string | null;
    backgroundTaskId: number | null;
    restoredByName: string | null;
    restoredDate: string | null;
    restoredFileCount: number;
    failedFileCount: number;
    databaseRestoredByName: string | null;
    databaseRestoredDate: string | null;
    databaseRestoreResult: string | null;
    status: number;
    statusName: string;
    createdByName: string;
    // Chỉ có ở trang chi tiết
    restoreFiles: IBackupRestoreFile[] | null;
    restoreDossiers: IBackupRestoreDossier[] | null;
}

export interface IBackupRestoreFile {
    objectKey: string;
    dossierId: number | null;
    sourceRunId: number | null;
    result: number;
    resultName: string;
}

// Tiến độ phục hồi gộp theo hồ sơ; dossierId trống là các tệp không thuộc hồ sơ nào
export interface IBackupRestoreDossier {
    dossierId: number | null;
    fileCode: string | null;
    fileCount: number;
    restoredCount: number;
    failedCount: number;
}

export interface IRestoreBackupFiles {
    runId: number;
    // Trống là cả lượt
    dossierIds: number[] | null;
    requestId: string;
}

export interface IRecordDatabaseRestore {
    restoredDate: string;
    result: string;
}
