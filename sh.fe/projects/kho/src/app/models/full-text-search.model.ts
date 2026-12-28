import { IBaseRequestPaging } from '@app/ui';

export interface IFindPagingFullText extends IBaseRequestPaging {
    fondsId?: number;
    // Chỉ API của cán bộ nhận
    groupId?: number;
    documentTypeId?: number;
    fromYear?: number;
    toYear?: number;
}

export interface IFullTextDocument {
    documentId: number;
    docId: string;
    dossierId: number;
    fileCode: string;
    dossierTitle: string;
    codeNumber?: string;
    codeNotation?: string;
    issuedDate?: string;
    organName?: string;
    subject?: string;
    // HTML do BE đã mã hoá, chỉ có thẻ mark
    subjectHighlight?: string;
    numberOfPage?: string;
    publishLevel: number;
    publishLevelName: string;
    pages: IFullTextPage[];
}

export interface IFullTextPage {
    pageNumber: number;
    // HTML do BE đã mã hoá, chỉ có thẻ mark
    highlight: string;
}

// pageNumber trống khi mở từ trích yếu
export interface IFullTextOpenEvent {
    item: IFullTextDocument;
    pageNumber: number | null;
}
