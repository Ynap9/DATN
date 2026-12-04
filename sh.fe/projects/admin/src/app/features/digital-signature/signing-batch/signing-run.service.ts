import { HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '@env/environment';
import { firstValueFrom } from 'rxjs';
import { ISignatureRequest, ISignatureResult, IViewSigningBatch } from '@/models/signing-batch.model';
import { IPluginCertificate, IPluginSignResult } from '@/models/plugin.model';
import { IBaseResponseWithData } from '@/shared/models/request-paging.base.models';
import { PluginAgentService } from '@/services/plugin-agent.service';
import { SigningBatchService } from '@/services/signing-batch.service';
import { PLUGIN_ERROR_CODE, PLUGIN_SESSION_HEADER, SIGNING_BATCH_STATUS, SIGNING_ERROR_CODE, SIGNING_PROGRESS_INTERVAL_MS } from '@/shared/constants/digital-signature.constants';

// Mã lỗi plugin nghĩa là phiên đã mất: lô tạm dừng, không đốt file thành lỗi
const SESSION_LOST_CODES: string[] = [PLUGIN_ERROR_CODE.SESSION_CLOSED, PLUGIN_ERROR_CODE.TOKEN_REMOVED];

// Số file đã ký tối thiểu trước khi tin vào tốc độ đo được
const MIN_SIGNED_FOR_SPEED = 3;

// Câu riêng cho lỗi mở phiên mà người dùng cần xử lý, không cho thử lại ngay
const SESSION_ERROR_MESSAGES: Record<number, string> = {
    [SIGNING_ERROR_CODE.CERTIFICATE_REVOKED]: 'Chứng thư số đã bị thu hồi, không thể ký.',
    [SIGNING_ERROR_CODE.CERTIFICATE_STATUS_UNAVAILABLE]: 'Không kiểm tra được trạng thái chứng thư (máy chủ OCSP không trả lời). Thử lại sau ít phút.',
    [SIGNING_ERROR_CODE.OTHER_BATCH_SIGNING]: 'Bạn đang ký một lô khác. Ký xong hoặc đóng phiên lô đó rồi mở lô này.',
    [SIGNING_ERROR_CODE.CERTIFICATE_NOT_RSA]: 'Chỉ nhận chứng thư số dùng khoá RSA.',
};

// Vòng ký của một lô: mở phiên plugin → mở phiên máy chủ → bắt đầu → lặp (lấy yêu cầu, plugin ký, nộp chữ ký).
// Service gốc để vòng ký sống qua điều hướng giữa các màn; mã phiên plugin chỉ ở bộ nhớ của PluginAgentService
@Injectable({ providedIn: 'root' })
export class SigningRunService {
    private readonly _agent = inject(PluginAgentService);
    private readonly _batchService = inject(SigningBatchService);

    batch: IViewSigningBatch | null = null;
    running = false;
    // consent: đang chờ người dùng đồng ý và nhập PIN ở plugin; running: đã bắt đầu ký
    phase: 'idle' | 'consent' | 'running' = 'idle';
    error: string | null = null;
    // Số file mỗi phút của lần chạy hiện tại, null khi chưa đủ file để đoán. Chốt theo nhịp đọc tiến độ:
    // tính theo đồng hồ ngay lúc vẽ thì mỗi lần vẽ ra một số khác
    filesPerMinute: number | null = null;
    private _startedAtMs = 0;
    private _baseSigned = 0;
    private _stopRequested = false;
    private _progressTimer: ReturnType<typeof setInterval> | null = null;

    constructor() {
        // Đóng tab giữa lô: đưa lô về tạm dừng và đóng phiên plugin (có thể bị trình duyệt bỏ, lưới an toàn là máy chủ)
        window.addEventListener('pagehide', () => this.releaseOnPageHide());
    }

    // Mở lại lô dở (running) khi vào màn, không ký
    attach(batch: IViewSigningBatch | null) {
        this.batch = batch;
        this.error = null;
    }

    // Chạy cả vòng ký tới khi lô dừng; trả khi lô xong, tạm dừng, lỗi hoặc người dùng dừng
    async run(batch: IViewSigningBatch, certificate: IPluginCertificate, fileCount: number, isOwnerConfirmed: boolean) {
        if (this.running) return;
        this.running = true;
        this.phase = 'consent';
        this.error = null;
        this._stopRequested = false;
        this.batch = batch;
        // Chỉ dừng lô / đóng phiên máy chủ do chính lần chạy này mở, để lỗi ở tab khác không làm dừng tab đang ký
        let serverSessionOpened = false;
        let started = false;

        try {
            const session = this.unwrap(await firstValueFrom(this._agent.openSession(certificate.thumbprint, fileCount)));
            this._agent.remember(session.maPhien);
            await this.openServerSession(batch.id, session.chungThuBase64, isOwnerConfirmed);
            serverSessionOpened = true;
            this.batch = this.unwrap(await firstValueFrom(this._batchService.start(batch.id)));
            started = true;
            this.phase = 'running';
            this._startedAtMs = Date.now();
            this._baseSigned = this.batch.signedFiles;
            this.startProgressPolling(batch.id);
            await this.loop(batch.id);
        } catch (error) {
            this.error = this.describe(error);
            // Vòng ký gãy giữa chừng: đưa lô về tạm dừng và trả phiên máy chủ ngay thay vì để máy chủ chờ chữ ký tới quá hạn.
            // Lô đã tự dừng hoặc mất mạng thì lời gọi lỗi, bỏ qua vì máy chủ tự tạm dừng khi quá hạn chờ chữ ký
            if (started) {
                await firstValueFrom(this._batchService.pause(batch.id, true)).catch(() => undefined);
            }
            if (serverSessionOpened) {
                await firstValueFrom(this._batchService.closeSession(batch.id, true)).catch(() => undefined);
            }
        } finally {
            this.stopProgressPolling();
            await this.refreshBatch(batch.id);
            if (this._agent.hasSession) {
                await firstValueFrom(this._agent.closeSession()).catch(() => this._agent.forget());
            }
            this.running = false;
            this.phase = 'idle';
            this.filesPerMinute = null;
        }
    }

    stop() {
        this._stopRequested = true;
    }

    async pause(batchId: number) {
        this._stopRequested = true;
        this.batch = (await firstValueFrom(this._batchService.pause(batchId))).data;
    }

    // Cả plugin lẫn máy chủ báo lỗi nghiệp vụ bằng HTTP 200 kèm status 0: phải kiểm trước khi đọc data
    private unwrap<T>(res: IBaseResponseWithData<T>): T {
        if (res.status !== 1) {
            throw new Error(SESSION_ERROR_MESSAGES[res.code] ?? res.message);
        }
        return res.data;
    }

    private async openServerSession(batchId: number, certificateBase64: string, isOwnerConfirmed: boolean) {
        try {
            const res = await firstValueFrom(this._batchService.openSession(batchId, { certificateBase64, isOwnerConfirmed }));
            if (res.status !== 1) {
                throw new Error(SESSION_ERROR_MESSAGES[res.code] ?? res.message);
            }
        } catch (error) {
            await firstValueFrom(this._agent.closeSession()).catch(() => this._agent.forget());
            throw error;
        }
    }

    private async loop(batchId: number) {
        let requests: ISignatureRequest[] = [];
        while (!this._stopRequested) {
            if (requests.length === 0) {
                const taken = await firstValueFrom(this._batchService.takeRequests(batchId));
                if (taken.status !== 1) {
                    if (taken.code === SIGNING_ERROR_CODE.SESSION_NOT_OPEN) return;
                    throw new Error(taken.message);
                }
                requests = taken.data;
                // Mảng rỗng là hết giờ chờ hoặc lô đã dừng: gọi lại khi lô còn đang ký
                if (requests.length === 0) {
                    if (!(await this.isSigning(batchId))) return;
                    continue;
                }
            }

            const signed = await this.signWithPlugin(requests);
            const submitted = await firstValueFrom(this._batchService.submitSignatures(batchId, signed.results));
            if (signed.sessionLost) return;
            if (submitted.status !== 1) {
                if (submitted.code === SIGNING_ERROR_CODE.SESSION_NOT_OPEN) return;
                throw new Error(submitted.message);
            }
            // Nộp chữ ký nhận luôn đợt yêu cầu kế tiếp
            requests = submitted.data;
        }
    }

    private async signWithPlugin(requests: ISignatureRequest[]): Promise<{ results: ISignatureResult[]; sessionLost: boolean }> {
        let pluginResults: IPluginSignResult[];
        try {
            const res = await firstValueFrom(this._agent.sign(requests.map((request) => ({ yeuCauId: request.requestId, duLieuBase64: request.dataBase64 }))));
            if (res.status !== 1) {
                return { results: requests.map((request) => this.toFailure(request.requestId, res.message, true)), sessionLost: true };
            }
            pluginResults = res.data;
        } catch {
            // Mất kết nối plugin giữa lô: coi như mất phiên để lô tạm dừng và ký tiếp được
            return { results: requests.map((request) => this.toFailure(request.requestId, 'Mất kết nối với plugin ký số', true)), sessionLost: true };
        }

        const byId = new Map(pluginResults.map((result) => [result.yeuCauId, result]));
        let sessionLost = false;
        const results = requests.map((request) => {
            const result = byId.get(request.requestId);
            if (result?.chuKyBase64) {
                return { requestId: request.requestId, signatureBase64: result.chuKyBase64, error: null, isSessionLost: false };
            }
            const lost = !!result?.ma && SESSION_LOST_CODES.includes(result.ma);
            sessionLost ||= lost;
            return this.toFailure(request.requestId, result?.loi ?? 'Plugin không trả chữ ký cho yêu cầu này', lost);
        });
        return { results, sessionLost };
    }

    private toFailure(requestId: string, message: string, isSessionLost: boolean): ISignatureResult {
        return { requestId, signatureBase64: null, error: message, isSessionLost };
    }

    private async isSigning(batchId: number) {
        const progress = await firstValueFrom(this._batchService.getProgress(batchId));
        return progress.status === 1 && progress.data.status === SIGNING_BATCH_STATUS.SIGNING;
    }

    private startProgressPolling(batchId: number) {
        this._progressTimer = setInterval(() => this.refreshBatch(batchId), SIGNING_PROGRESS_INTERVAL_MS);
    }

    private stopProgressPolling() {
        if (this._progressTimer) {
            clearInterval(this._progressTimer);
            this._progressTimer = null;
        }
    }

    private async refreshBatch(batchId: number) {
        try {
            const progress = (await firstValueFrom(this._batchService.getProgress(batchId))).data;
            if (this.batch && this.batch.id === batchId) {
                this.batch = { ...this.batch, ...progress };
                this.measureSpeed(this.batch.signedFiles);
            }
        } catch {
            // Lần đếm tiến độ lỗi không làm hỏng vòng ký
        }
    }

    private measureSpeed(signedFiles: number) {
        if (this.phase !== 'running') return;
        const minutes = (Date.now() - this._startedAtMs) / 60000;
        const signed = signedFiles - this._baseSigned;
        this.filesPerMinute = signed >= MIN_SIGNED_FOR_SPEED && minutes > 0 ? signed / minutes : null;
    }

    private describe(error: unknown) {
        if (error instanceof HttpErrorResponse) {
            if (error.status === 0) return 'Không kết nối được. Kiểm tra plugin ký số đang chạy và mạng.';
            const code = (error.error as { code?: number } | null)?.code;
            return (code && SESSION_ERROR_MESSAGES[code]) || (error.error as { message?: string } | null)?.message || 'Có lỗi khi ký, vui lòng thử lại.';
        }
        return error instanceof Error ? error.message : 'Có lỗi khi ký, vui lòng thử lại.';
    }

    private releaseOnPageHide() {
        if (!this.running || !this.batch) return;
        // keepalive để request còn đi được khi tab đóng; lỗi bị bỏ vì máy chủ tự tạm dừng khi quá hạn chờ chữ ký
        fetch(`${environment.baseUrl}/api/v1/digital-signature/signing-batch/${this.batch.id}/pause`, { method: 'POST', keepalive: true, credentials: 'include' }).catch(() => undefined);
        fetch(`${environment.pluginUrl}/api/plugin/ky-so/dong-phien`, {
            method: 'POST',
            keepalive: true,
            headers: this._agent.currentSessionCode ? { [PLUGIN_SESSION_HEADER]: this._agent.currentSessionCode } : {},
        }).catch(() => undefined);
    }
}
