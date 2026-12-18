import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { BaseComponent, SharedImports } from '@app/ui';
import { CheckboxModule } from 'primeng/checkbox';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize, forkJoin } from 'rxjs';
import { ITopic } from '@/models/topic.model';
import { TopicService } from '@/services/topic.service';

// Chọn các chuyên đề chứa hồ sơ, đánh dấu sẵn chuyên đề đang chứa; hồ sơ không Đang lưu chỉ bỏ ra được, không gắn mới
@Component({
    selector: 'app-dossier-topic-dialog',
    imports: [SharedImports, CheckboxModule],
    templateUrl: './dossier-topic-dialog.component.html',
})
export class DossierTopicDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _topicService = inject(TopicService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly dossierId: number = this._config.data.dossierId;
    readonly canAdd: boolean = this._config.data.canAdd;

    topics: ITopic[] = [];
    currentIds: number[] = [];
    selectedIds: number[] = [];
    submitting = false;

    override ngOnInit(): void {
        this.loading = true;
        forkJoin([this._topicService.findAll(), this._topicService.findTopicsOfDossier(this.dossierId)])
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe(([topicsRes, currentRes]) => {
                if (!this.isResponseSucceed(topicsRes) || !this.isResponseSucceed(currentRes)) return;
                this.topics = topicsRes.data;
                this.currentIds = currentRes.data;
                this.selectedIds = [...currentRes.data];
            });
    }

    isDisabled(topic: ITopic) {
        return !this.canAdd && !this.currentIds.includes(topic.id);
    }

    close() {
        this._ref.close(false);
    }

    submit() {
        this.submitting = true;
        this._topicService
            .setTopicsOfDossier(this.dossierId, this.selectedIds)
            .pipe(
                finalize(() => (this.submitting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => this.isResponseSucceed(res, true, 'Đã lưu chuyên đề của hồ sơ') && this._ref.close(true));
    }
}
