// BE: api/v1/digital-signature/plugin
export interface IViewPluginVersion {
    version: string;
    isSupported: boolean;
    supportedVersions: string[];
    reason: string | null;
}

export interface IViewPluginSetup {
    fileName: string;
    exists: boolean;
}

// Plugin chạy ở máy người dùng (http://127.0.0.1:17739), trả cùng envelope với BE
export interface IPluginStatus {
    ten: string;
    phienBan: string;
    sanSang: boolean;
}

export interface IPluginCertificate {
    subject: string;
    commonName: string;
    issuer: string;
    issuerCommonName: string;
    serialNumber: string;
    thumbprint: string;
    source: number;
    keyProvider: string | null;
    validFrom: string;
    validTo: string;
    hasPrivateKey: boolean;
    isExpired: boolean;
    allowsSigning: boolean;
    reason: string | null;
}

export interface IPluginCertScanResult {
    certificates: IPluginCertificate[];
    storeDiagnostics: string[];
}

export interface IPluginOpenSession {
    thumbprint: string;
    commonName: string;
    chungThuBase64: string;
    maPhien: string;
}

export interface IPluginSignRequest {
    yeuCauId: string;
    duLieuBase64: string;
}

export interface IPluginSignResult {
    yeuCauId: string;
    chuKyBase64: string | null;
    loi: string | null;
    ma: string | null;
}
