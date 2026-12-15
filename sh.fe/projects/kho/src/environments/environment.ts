import { IEnvironment } from '@/shared/models/environment.models';

// authClientSecret phải trùng AuthServer:ClientSecret của kho.be.api; baseUrl là địa chỉ đầy đủ của API (đổi khi triển khai)
export const environment: IEnvironment = {
    production: false,
    baseUrl: 'http://localhost:5275',
    authGrantType: 'password',
    authClientId: 'client-web',
    authClientSecret: 'WLXNfPgkQb5sv6txCqKpPdfzwPkxrlEs',
    authScope: 'openid offline_access',
    appUrl: 'http://localhost:4300',
    pluginUrl: 'http://127.0.0.1:17739',
};
