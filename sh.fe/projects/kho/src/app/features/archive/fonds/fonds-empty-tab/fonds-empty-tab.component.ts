import { Component, input } from '@angular/core';

// Tab mô tả do cơ quan nộp gửi kèm từng lần nộp (TT05 Đ22.1a): đợt nền chưa có thu nộp nên để trống, dùng chung cho 3 tab
@Component({
    selector: 'app-fonds-empty-tab',
    template: `
        <div class="flex flex-col items-center gap-3 px-6 py-12 text-center">
            <i class="pi pi-inbox text-4xl text-muted-color"></i>
            <b>Chưa có lần nộp nào gửi {{ subject() }}</b>
            <p class="max-w-2xl text-sm text-muted-color">
                Lịch sử đơn vị hình thành phông, lịch sử phông, phương án phân loại gốc và hướng dẫn xác định giá trị do cơ quan nộp gửi kèm
                từng lần nộp (TT05 Đ22.1a); có khi làm luồng thu nộp. Kho lưu từng bản theo lần nộp, chỉ xem.
            </p>
        </div>
    `,
})
export class FondsEmptyTabComponent {
    // Tên tab viết thường để ghép vào câu, ví dụ "lịch sử phông"
    subject = input.required<string>();
}
