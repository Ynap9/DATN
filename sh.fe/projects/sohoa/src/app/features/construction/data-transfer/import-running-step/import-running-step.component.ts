import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BACKGROUND_TASK_URL } from '@/shared/constants/background-task.constants';
import { IMPORT_RUNNING_STAGES } from '../data-transfer.constants';

// Bước 4 lúc import nền đang chạy (do mình hoặc người khác): tiến độ theo tác vụ, rời màn vào lại vẫn thấy; chỉ hiển thị
@Component({
    selector: 'app-import-running-step',
    imports: [RouterLink],
    templateUrl: './import-running-step.component.html',
})
export class ImportRunningStepComponent {
    taskId = input.required<number>();
    progress = input.required<number>();
    progressText = input<string | null>(null);
    // Tóm tắt lựa chọn bước 1–3; vào lại màn hoặc import của người khác thì không có
    chips = input<string[]>([]);
    canViewTasks = input(false);

    readonly taskListUrl = BACKGROUND_TASK_URL;
    readonly stages = computed(() => IMPORT_RUNNING_STAGES.map((stage) => ({ label: stage.label, isReached: this.progress() >= stage.progress })));
}
