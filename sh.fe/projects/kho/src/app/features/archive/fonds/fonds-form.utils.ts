import { AbstractControl, FormGroup } from '@angular/forms';

// Ô nhập chung chạy OnPush, chỉ vẽ lại lỗi khi nhận giá trị: gán lại giá trị cho các ô đang lỗi để lỗi hiện ngay sau khi bấm Lưu
export function refreshInvalidControls(form: FormGroup) {
    Object.values<AbstractControl>(form.controls)
        .filter((control) => control.enabled && control.invalid)
        .forEach((control) => control.setValue(control.value));
}
