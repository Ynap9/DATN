// BE: api/v1/digital-signature/verify và diagnostics
export interface ISignatureCondition {
    code: number;
    status: number;
    message: string;
}

export interface ISignatureReport {
    index: number;
    subFilter: string | null;
    claimedSignedAt: string | null;
    signerName: string | null;
    signerOrganization: string | null;
    serialNumber: string | null;
    issuer: string | null;
    keyBits: number | null;
    timestampUtc: string | null;
    padesLevel: string;
    signingTimeAttributePresent: boolean;
    conclusion: number;
    conditions: ISignatureCondition[];
    warnings: string[];
}

export interface IVerifySignatureResult {
    fileName: string;
    sizeBytes: number;
    sha256: string;
    message: string | null;
    reports: ISignatureReport[];
}

export interface IDiagnosticItem {
    key: string;
    name: string;
    status: number;
    message: string;
}

export interface IDiagnostic {
    items: IDiagnosticItem[];
}
