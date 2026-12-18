import { IBaseRequestPaging } from '@app/ui';

export interface IFindPagingFormTemplate extends IBaseRequestPaging {
    source?: number;
    module?: string;
}

export interface IViewFormTemplate {
    code: string;
    name: string;
    source: number;
    sourceName: string;
    module: string;
    moduleName: string;
    basis: string;
    modifiedDate: string | null;
}

export interface IViewFormTextField {
    key: string;
    label: string;
    value: string;
}

// Trường số liệu do luồng nghiệp vụ tự điền; có columns là bảng
export interface IViewFormDataField {
    name: string;
    columns: string[] | null;
}

export interface IViewFormTemplateDetail extends IViewFormTemplate {
    textFields: IViewFormTextField[];
    dataFields: IViewFormDataField[];
}

export interface IUpdateFormTemplateTexts {
    textValues: Record<string, string>;
}

export interface IPreviewFormTemplate {
    textValues?: Record<string, string>;
    withSampleData: boolean;
}
