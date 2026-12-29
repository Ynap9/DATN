export interface IDashboardSummary {
    fondsCount: number;
    dossierCount: number;
    packageCount: number;
    documentCount: number;
    pageCount: number;
    totalSize: number;
    disposalReviewCount: number;
    destroyedCount: number;
    publishLevels: IDashboardPublishLevelCount[];
    documentTypes: IDashboardDocumentTypeCount[];
}

export interface IDashboardPublishLevelCount {
    level: number;
    levelName: string;
    count: number;
}

export interface IDashboardDocumentTypeCount {
    typeName: string;
    count: number;
}

// Ngày không phát sinh thì không có dòng
export interface IDashboardDayCount {
    date: string;
    kind: number;
    count: number;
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
    receivedDays: IDashboardDayCount[];
    requestDays: IDashboardDayCount[];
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

// color là tên token --app-*
export interface IHomePart {
    label: string;
    value: number;
    color: string;
}

export interface IHomeChartSeries {
    label: string;
    data: number[];
    color: string;
}

// labels, titles và data của từng dãy cùng thứ tự; titles hiện ở tooltip
export interface IHomeChart {
    labels: string[];
    titles: string[];
    series: IHomeChartSeries[];
}
