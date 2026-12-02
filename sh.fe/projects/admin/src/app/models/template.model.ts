import { IBaseRequestPaging } from '@/shared/models/request-paging.base.models';

export interface IFindPagingTemplate extends IBaseRequestPaging {}

export interface IViewTemplate {
    id: number;
    name: string;
    description: string | null;
    kind: number;
    createdByName: string | null;
    stampImageUrl: string | null;
    wetSignatureImageUrl: string | null;
    createdDate: string | null;
    modifiedDate: string | null;
}

export interface ITemplatePosition {
    kind: number;
    pageNumber: number;
    xRatio: number;
    yRatio: number;
    widthRatio: number;
    heightRatio: number;
}

export interface IViewTemplateDetail {
    id: number;
    name: string;
    description: string | null;
    kind: number;
    signingReason: string | null;
    signingLocation: string | null;
    stampImageUrl: string | null;
    wetSignatureImageUrl: string | null;
    isShowDigitalSignature: boolean;
    isDigitalSignatureInImage: boolean;
    allowSigningSignedPdf: boolean;
    stampIntensity: number;
    wetSignatureIntensity: number;
    wetSignatureStrokeWidth: number;
    digitalSignatureColor: string;
    wetSignatureColor: string | null;
    digitalSignatureFont: string;
    digitalSignatureFontSize: number;
    createdDate: string | null;
    modifiedDate: string | null;
    positions: ITemplatePosition[];
}

export interface ICreateTemplate {
    name: string;
    description: string | null;
    kind: number;
}

export interface IUpdateTemplate {
    name: string;
}

// PUT config ghi đè toàn bộ: luôn gửi đủ trường; ảnh gửi dạng multipart
export interface IUpdateConfigTemplate {
    signingReason: string | null;
    signingLocation: string | null;
    isShowDigitalSignature: boolean;
    isDigitalSignatureInImage: boolean;
    allowSigningSignedPdf: boolean;
    stampIntensity: number;
    wetSignatureIntensity: number;
    wetSignatureStrokeWidth: number;
    digitalSignatureColor: string;
    wetSignatureColor: string | null;
    digitalSignatureFont: string;
    digitalSignatureFontSize: number;
    stampImage: File | null;
    wetSignatureImage: File | null;
    isRemoveStampImage: boolean;
    isRemoveWetSignatureImage: boolean;
    positions: ITemplatePosition[];
}
