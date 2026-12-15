export interface IEnvironment {
    production: boolean;
    baseUrl: string;
    authGrantType: string;
    authClientId: string;
    authClientSecret: string;
    authScope: string;
    appUrl: string;
    // Địa chỉ plugin ký số chạy trên máy người ký
    pluginUrl: string;
}
