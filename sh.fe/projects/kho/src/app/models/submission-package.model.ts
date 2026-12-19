export interface IPackageRange {
    fromNo: number | null;
    toNo: number | null;
}

export interface IUploadPackageResult {
    accessionId: number;
    backgroundTaskId: number | null;
    packageIds: number[];
}

export interface ISubmissionPackage {
    id: number;
    sortOrder: number;
    fileName: string;
    size: number;
    fromNo: number | null;
    toNo: number | null;
    status: number;
    statusName: string;
    dossierCount: number;
    documentCount: number;
    errors: string[];
    warnings: string[];
    backgroundTaskId: number | null;
    createdByName: string | null;
    createdDate: string | null;
}

export interface ISubmissionPackages {
    registrationId: number;
    registrationStatus: number;
    catalogCount: number;
    submittedCount: number;
    missingCodes: string[];
    canUpload: boolean;
    packages: ISubmissionPackage[];
}

export interface ISubmissionAttachment {
    id: number;
    kind: number;
    kindName: string;
    fileName: string;
    size: number;
    createdByName: string | null;
    createdDate: string | null;
}

export interface ISubmissionAttachments {
    canEdit: boolean;
    items: ISubmissionAttachment[];
}
