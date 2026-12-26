import { IBaseRequestPaging } from '@app/ui';

export interface ICreatePackageSession {
    packageType: number;
    metadataTypes: number[];
}

export interface IExcelSheetTemplate {
    sheetName: string;
    headers: string[];
}

export interface IViewCreatePackageSession {
    id: number;
    sheets: IExcelSheetTemplate[];
}

export interface IPackageUploadIssue {
    relativePath: string;
    reason: string | null;
}

export interface IViewAddFilesPackageSession {
    acceptedCount: number;
    skipped: IPackageUploadIssue[];
    rejected: IPackageUploadIssue[];
}

export interface IPackageSessionProgress {
    id: number;
    status: string;
    totalDocument: number;
    doneDocument: number;
    errorDocument: number;
    warningDocument: number;
    startedDate: string | null;
    finishedDate: string | null;
    failReason: string | null;
    // Tác vụ nền đang giữ phiên (kiểm hoặc dựng) và trạng thái của nó (BACKGROUND_TASK_STATUS); null khi không có tác vụ chạy
    backgroundTaskId: number | null;
    backgroundTaskStatus: number | null;
}

export interface IPackageDossier {
    id: number;
    excelDocumentId: number;
    packageCode: string | null;
    rowIndex: number;
    folderName: string;
    status: string;
    errorSummary: string | null;
    documentCount: number;
}

export interface IPackageMatchedColumn {
    header: string;
    elementName: string;
    displayName: string;
    score: number;
}

export interface IPackageSheetReport {
    sheetName: string;
    metadataType: number;
    matched: IPackageMatchedColumn[];
    missing: string[];
    missingRequired: string[];
    unused: string[];
}

export interface IPackageExcelReport {
    excelDocumentId: number;
    relativePath: string;
    errors: string[];
    sheets: IPackageSheetReport[];
}

export interface IViewPackageSessionResult {
    id: number;
    packageType: number;
    metadataTypes: string;
    rootFolderName: string | null;
    status: string;
    failReason: string | null;
    fondsCode: string | null;
    archiveCode: string | null;
    archiveName: string | null;
    registrationCode: string | null;
    dossiers: IPackageDossier[];
    excels: IPackageExcelReport[];
}

export interface IFindPagingPackageDocument extends IBaseRequestPaging {
    dossierId?: number;
    status?: string;
}

export interface IPackageDocument {
    id: number;
    dossierId: number | null;
    fileRole: string;
    metadataType: number | null;
    relativePath: string;
    fileName: string;
    extension: string;
    mimeType: string;
    sizeBytes: number;
    sha256: string;
    docKey: string | null;
    status: string;
    reason: string | null;
    isSigned: boolean;
    pdfAPart: string | null;
    pageCount: number | null;
}

export interface IBuildPackageSession {
    fondsCode: string;
    archiveCode: string | null;
    archiveName: string | null;
    registrationCode: string | null;
}

export interface IPackageBuildProgress {
    id: number;
    buildStatus: string | null;
    buildTotal: number;
    buildDone: number;
    buildFailReason: string | null;
    backgroundTaskId: number | null;
    backgroundTaskStatus: number | null;
}

export interface IPackageBuild {
    id: number;
    packageCode: string | null;
    packageObjid: string | null;
    packageFileName: string | null;
    packageSize: number | null;
    downloadUrl: string;
}
