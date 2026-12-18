import { CanDeactivateFn } from '@angular/router';

export interface IHasUnsavedChanges {
    canDeactivate(): boolean | Promise<boolean>;
}

// Màn tự hỏi người dùng khi còn thay đổi chưa lưu; guard chỉ chờ câu trả lời
export const unsavedChangesGuard: CanDeactivateFn<IHasUnsavedChanges> = (component) => component.canDeactivate();
