export interface IProcessDossierStep {
    date: string;
    name: string;
    userName?: string;
}

export interface IProcessDossierFile {
    group: number;
    groupName: string;
    name: string;
    fileName?: string;
    date?: string;
    note?: string;
    hasFile: boolean;
    minutesId?: number;
    attachmentId?: number;
}

export interface IProcessDossier {
    registrationId: number;
    code?: string;
    reportedDate?: string;
    steps: IProcessDossierStep[];
    files: IProcessDossierFile[];
}

export interface IProcessDossierZip {
    status: number;
    statusName: string;
    progress?: number;
    downloadUrl?: string;
    errorMessage?: string;
}

// Kết quả gửi báo cáo: số người nhận thông báo, số thư gửi được
export interface ISubmissionReportResult {
    reportedDate: string;
    recipientCount: number;
    mailSentCount: number;
}
