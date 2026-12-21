export interface IDashboardSummary {
    fondsCount: number;
    dossierCount: number;
    packageCount: number;
    documentCount: number;
    pageCount: number;
    totalSize: number;
    disposalReviewCount: number;
    destroyedCount: number;
}

export interface IDashboardAttention {
    type: number;
    typeName: string;
    count: number;
    refId: number | null;
}

export interface IDashboardRequestCount {
    kind: number;
    kindName: string;
    total: number;
    openCount: number;
    doneCount: number;
    rejectedCount: number;
    cancelledCount: number;
}

export interface IDashboardOnTime {
    onTimeCount: number;
    total: number;
    percent: number | null;
}

export interface IDashboardActivity {
    fromDate: string;
    toDate: string;
    completedRegistrationCount: number;
    receivedDossierCount: number;
    receivedPackageCount: number;
    requests: IDashboardRequestCount[];
    newReaderCount: number;
    backupPassedCount: number;
    backupNotPassedCount: number;
    integrityRunCount: number;
    integrityErrorRunCount: number;
    signatureExpiringCount: number | null;
    registrationOnTime: IDashboardOnTime;
    requestOnTime: IDashboardOnTime;
}

export interface IDashboardPeriod {
    fromDate: string;
    toDate: string;
}
