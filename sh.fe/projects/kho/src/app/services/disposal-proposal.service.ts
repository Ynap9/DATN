import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { IBaseResponse, IBaseResponsePaging, IBaseResponseWithData } from '@app/ui';
import { DownloadService } from '@/core/http/download.service';
import {
    IAppraiseDisposalProposal,
    ICreateDisposalProposal,
    IDecideDisposalProposal,
    IDisposalProposal,
    IDisposalProposalDetail,
    IFindPagingDisposalProposal,
    IUpdateDisposalProposal,
} from '@/models/disposal-proposal.model';
import { apiUrl } from '@/shared/utils/api-url';

@Injectable({ providedIn: 'root' })
export class DisposalProposalService {
    api = apiUrl('disposal/proposal');
    http = inject(HttpClient);
    private readonly _downloadService = inject(DownloadService);

    findPaging(query: IFindPagingDisposalProposal) {
        return this.http.get<IBaseResponsePaging<IDisposalProposal>>(this.api, { params: { ...query } });
    }

    findById(id: number) {
        return this.http.get<IBaseResponseWithData<IDisposalProposalDetail>>(`${this.api}/${id}`);
    }

    create(body: ICreateDisposalProposal) {
        return this.http.post<IBaseResponseWithData<{ id: number; code: string }>>(this.api, body);
    }

    update(id: number, body: IUpdateDisposalProposal) {
        return this.http.put<IBaseResponse>(`${this.api}/${id}`, body);
    }

    submit(id: number) {
        return this.http.post<IBaseResponse>(`${this.api}/${id}/submit`, {});
    }

    return(id: number, reason: string) {
        return this.http.post<IBaseResponse>(`${this.api}/${id}/return`, { reason });
    }

    appraise(id: number, body: IAppraiseDisposalProposal) {
        return this.http.post<IBaseResponse>(`${this.api}/${id}/appraise`, body);
    }

    exportAppraisal(id: number) {
        return this._downloadService.get(`${this.api}/${id}/appraisal-file`);
    }

    decide(id: number, body: IDecideDisposalProposal) {
        const form = new FormData();
        form.append('decisionNo', body.decisionNo);
        form.append('decisionDate', body.decisionDate);
        form.append('decisionSigner', body.decisionSigner);
        form.append('file', body.file);
        return this.http.post<IBaseResponse>(`${this.api}/${id}/decide`, form);
    }

    findDecisionFileUrl(id: number) {
        return this.http.get<IBaseResponseWithData<{ url: string; fileName: string }>>(`${this.api}/${id}/decision-file`);
    }

    execute(id: number, confirmCode: string, requestId: string) {
        return this.http.post<IBaseResponseWithData<number>>(`${this.api}/${id}/execute`, { confirmCode, requestId });
    }
}
