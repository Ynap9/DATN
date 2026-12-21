import { DatePipe } from '@angular/common';
import { Component, input } from '@angular/core';
import { IUsageRequestDetail } from '@/models/usage-request.model';
import { REQUEST_KIND } from '@/shared/constants/usage.constants';

// Phần khai của phiếu (mục đích, cách nhận, nội dung phiếu cung cấp thông tin), dùng chung cho màn độc giả và màn viên chức
@Component({
    selector: 'app-usage-request-info',
    imports: [DatePipe],
    template: `
        @let r = request();
        <div class="grid grid-cols-1 gap-x-8 text-sm md:grid-cols-2">
            @if (showReader()) {
                <div class="flex gap-3 border-b border-[var(--app-line)] py-2">
                    <span class="w-40 shrink-0 text-muted-color">Độc giả</span><span class="min-w-0 break-words">{{ r.readerName }}@if (r.readerEmail) { · {{ r.readerEmail }} }</span>
                </div>
            }
            @if (r.kind === kinds.INFO) {
                <div class="flex gap-3 border-b border-[var(--app-line)] py-2"><span class="w-40 shrink-0 text-muted-color">Hình thức</span><span>{{ r.infoFormName }}</span></div>
                <div class="flex gap-3 border-b border-[var(--app-line)] py-2 md:col-span-2">
                    <span class="w-40 shrink-0 text-muted-color">Chủ đề</span><span class="min-w-0 break-words">{{ r.infoTopic }}</span>
                </div>
                @if (r.catalogFields.length) {
                    <div class="flex gap-3 border-b border-[var(--app-line)] py-2 md:col-span-2">
                        <span class="w-40 shrink-0 text-muted-color">Trường tin</span><span>{{ fieldNames() }}</span>
                    </div>
                }
                @if (r.infoDescription) {
                    <div class="flex gap-3 border-b border-[var(--app-line)] py-2 md:col-span-2">
                        <span class="w-40 shrink-0 text-muted-color">Mô tả</span><span class="min-w-0 break-words whitespace-pre-line">{{ r.infoDescription }}</span>
                    </div>
                }
            }
            <div class="flex gap-3 border-b border-[var(--app-line)] py-2 md:col-span-2">
                <span class="w-40 shrink-0 text-muted-color">Mục đích</span><span class="min-w-0 break-words whitespace-pre-line">{{ r.purpose }}</span>
            </div>
            @if (r.researchTopic) {
                <div class="flex gap-3 border-b border-[var(--app-line)] py-2 md:col-span-2">
                    <span class="w-40 shrink-0 text-muted-color">Chủ đề nghiên cứu</span><span class="min-w-0 break-words">{{ r.researchTopic }}</span>
                </div>
            }
            <div class="flex gap-3 border-b border-[var(--app-line)] py-2">
                <span class="w-40 shrink-0 text-muted-color">Cách nhận</span><span class="min-w-0 break-words">{{ r.deliveryMethodName }}@if (r.deliveryAddress) { · {{ r.deliveryAddress }} }</span>
            </div>
            <div class="flex gap-3 border-b border-[var(--app-line)] py-2">
                <span class="w-40 shrink-0 text-muted-color">Hạn trả lời</span>
                <span [style.color]="r.isOverdue ? 'var(--app-red)' : null" [class.font-semibold]="r.isOverdue">{{ r.deadline | date: 'dd/MM/yyyy' }}</span>
            </div>
            @if (r.readUntil) {
                <div class="flex gap-3 border-b border-[var(--app-line)] py-2"><span class="w-40 shrink-0 text-muted-color">Đọc tới</span><span>{{ r.readUntil | date: 'dd/MM/yyyy' }}</span></div>
            }
            @if (r.paidConfirmedDate) {
                <div class="flex gap-3 border-b border-[var(--app-line)] py-2">
                    <span class="w-40 shrink-0 text-muted-color">Đã thu</span><span>{{ r.paidConfirmedByName }} · {{ r.paidConfirmedDate | date: 'dd/MM/yyyy' }}</span>
                </div>
            }
        </div>
    `,
})
export class UsageRequestInfoComponent {
    readonly kinds = REQUEST_KIND;
    readonly request = input.required<IUsageRequestDetail>();
    readonly showReader = input(false);

    fieldNames() {
        return this.request().catalogFields.map((field) => field.name).join(', ');
    }
}
