import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { AppInputTextComponent, BaseComponent, SharedImports } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { ITopicDetail } from '@/models/topic.model';
import { TopicService } from '@/services/topic.service';
import { TOPIC_MAX_LENGTH } from '@/shared/constants/archive.constants';

// Thêm chuyên đề, hoặc sửa chuyên đề đang chọn; đóng hộp trả Id chuyên đề vừa lưu
@Component({
    selector: 'app-topic-form',
    imports: [SharedImports, AppInputTextComponent],
    templateUrl: './topic-form.component.html',
})
export class TopicFormComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _topicService = inject(TopicService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly topic: ITopicDetail | undefined = this._config.data?.topic;
    readonly maxLength = TOPIC_MAX_LENGTH;

    submitting = false;

    override form = new FormGroup({
        name: new FormControl(this.topic?.name ?? '', { nonNullable: true, validators: [Validators.required] }),
        description: new FormControl(this.topic?.description ?? '', { nonNullable: true }),
    });

    close() {
        this._ref.close();
    }

    onSubmit() {
        if (this.isFormInvalid()) return;

        const value = this.form.getRawValue();
        const body = { name: value.name.trim(), description: value.description?.trim() || null };
        this.submitting = true;
        if (this.topic) {
            const id = this.topic.id;
            this._topicService
                .update(id, body)
                .pipe(
                    finalize(() => (this.submitting = false)),
                    takeUntilDestroyed(this._destroyRef),
                )
                .subscribe((res) => this.isResponseSucceed(res, true, 'Đã cập nhật chuyên đề') && this._ref.close(id));
        } else {
            this._topicService
                .create(body)
                .pipe(
                    finalize(() => (this.submitting = false)),
                    takeUntilDestroyed(this._destroyRef),
                )
                .subscribe((res) => this.isResponseSucceed(res, true, 'Đã thêm chuyên đề') && this._ref.close(res.data));
        }
    }
}
