export interface IFondsForImport {
    id: number;
    code: string;
    name: string;
    // Phông có cơ quan hình thành thì cơ quan nộp cố định; null là phông sưu tập
    agencyId: number | null;
}

export interface ICreateArchiveImportResult {
    accessionId: number;
    backgroundTaskId: number | null;
}

export interface IArchiveImport {
    id: number;
    fondsId: number;
    fondsCode: string;
    fondsName: string;
    agencyId: number;
    agencyName: string;
    accessionNo: number | null;
    status: number;
    statusName: string;
    backgroundTaskId: number | null;
    packageCount: number;
    dossierCount: number;
    documentCount: number;
    pendingDuplicateCount: number;
    skippedCount: number;
    failedPackageCount: number;
    totalSize: number;
    createdByName: string | null;
    createdDate: string | null;
    packages: IArchiveImportPackage[];
}

export interface IArchiveImportPackage {
    accessionPackageId: number;
    fileName: string;
    status: number;
    fileCode: string | null;
    dossierId: number | null;
    documentCount: number;
    errors: string[];
    warnings: string[];
}
