import { HttpResponse } from '@angular/common/http';
import { Utils } from '@sh/ui';
import { DialogService } from 'primeng/dynamicdialog';
import { from, map, Observable, switchMap } from 'rxjs';
import { DownloadService } from '@/core/http/download.service';
import { IBaseResponse } from '@/shared/models/request-paging.base.models';
import { readErrorResponse } from '@/shared/utils/file-response';
import { AiProviderApiKeyComponent } from './ai-provider-api-key/ai-provider-api-key.component';
import { AiProviderFormComponent } from './ai-provider-form/ai-provider-form.component';

// Đóng dialog với id nhà cung cấp vừa lưu; huỷ thì không trả gì
export function openAiProviderForm(dialogService: DialogService, providerId?: number) {
    return dialogService.open(AiProviderFormComponent, {
        header: providerId ? 'Sửa nhà cung cấp AI' : 'Thêm nhà cung cấp AI',
        width: '860px',
        modal: true,
        closable: true,
        data: { providerId },
    });
}

// Đóng dialog với true khi key đã đổi (đặt mới hoặc xoá)
export function openAiProviderApiKey(dialogService: DialogService, providerId: number) {
    return dialogService.open(AiProviderApiKeyComponent, { header: 'API key', width: '620px', modal: true, closable: true, data: { providerId } });
}

// File API key cũng là JSON: lỗi nghiệp vụ là ApiResponse (có status, code), còn file key thì không có hai trường đó
export function downloadAiProviderApiKey(downloadService: DownloadService, url: string): Observable<IBaseResponse | null> {
    return downloadService.get(url).pipe(
        switchMap((response: HttpResponse<Blob>) =>
            from(readErrorResponse(response)).pipe(
                map((json) => {
                    const error = json && 'status' in json && 'code' in json ? json : null;
                    if (!error) {
                        Utils.makeDownload(response, url);
                    }
                    return error;
                }),
            ),
        ),
    );
}
