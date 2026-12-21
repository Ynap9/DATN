import { IBaseRequestPaging } from '@app/ui';
import { IDisposalListItem } from './disposal-list.model';

export interface IFindPagingDisposalProposal extends IBaseRequestPaging {
    status?: number;
}

export interface IDisposalProposal {
    id: number;
    code: string;
    listYear: number;
    status: number;
    statusName: string;
    dossierItemCount: number;
    documentItemCount: number;
    agreedCount: number;
    destroyedCount: number;
    createdDate: string | null;
    createdByName: string | null;
    proposedDate: string | null;
    proposedByName: string | null;
    appraisedDate: string | null;
    decisionNo: string | null;
    decisionDate: string | null;
}

export interface IDisposalProposalItem {
    id: number;
    listItem: IDisposalListItem;
    warningAcknowledged: boolean;
    appraisalResult: number | null;
    appraisalResultName: string | null;
    appraisalNote: string | null;
    executeStatus: number | null;
    executeStatusName: string | null;
    executeError: string | null;
    executedDate: string | null;
}

export interface IDisposalProposalHistory {
    content: string;
    userName: string | null;
    createdDate: string;
}

export interface IDisposalProposalDetail extends IDisposalProposal {
    note: string | null;
    appraisedByName: string | null;
    appraisalOpinion: string | null;
    returnReason: string | null;
    decisionSigner: string | null;
    hasDecisionFile: boolean;
    executedByName: string | null;
    executedDate: string | null;
    backgroundTaskId: number | null;
    // Tác vụ thực hiện hủy gần nhất còn chờ hoặc đang chạy
    isTaskRunning: boolean;
    taskProgress: number;
    taskProgressText: string | null;
    // Phần dữ liệu hủy còn bản sao và lý do
    executionNotes: string[];
    items: IDisposalProposalItem[];
    histories: IDisposalProposalHistory[];
}

export interface IDisposalProposalSelection {
    listItemId: number;
    warningAcknowledged: boolean;
}

export interface IUpdateDisposalProposal {
    note: string;
    items: IDisposalProposalSelection[];
}

export interface ICreateDisposalProposal extends IUpdateDisposalProposal {
    listYear: number;
}

export interface IAppraiseDisposalProposal {
    opinion: string;
    items: { id: number; result: number; note: string }[];
}

export interface IDecideDisposalProposal {
    decisionNo: string;
    decisionDate: string;
    decisionSigner: string;
    file: File;
}
