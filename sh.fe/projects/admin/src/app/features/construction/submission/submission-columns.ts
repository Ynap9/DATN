import { IListSubmission, ISubmissionColumn } from '@/models/submission.model';
import { CellViewTypes } from '@/shared/constants/data-table.constants';
import { IColumn, ITableAction } from '@/shared/models/data-table.models';
import {
    SubmissionCheckStatusCellComponent,
    SubmissionHolderCellComponent,
    SubmissionQaStatusCellComponent,
    SubmissionReturnCountCellComponent,
    SubmissionSignedCellComponent,
} from './submission-status-cell/submission-status-cell.component';

// Dòng bảng Nhập liệu: thêm giá trị trường theo documentFieldId để cột động đọc bằng field 'fieldValues.<id>'
export type SubmissionRow = IListSubmission & { fieldValues: Record<number, string> };

export const SUBMISSION_ACTIONS = {
    CHECK: 'check',
    QA: 'qa',
    HISTORY: 'history',
    VIEW_SIGNED: 'viewSigned',
} as const;

const CENTER_STYLE = 'text-align: center';
const NOWRAP_STYLE = 'white-space: nowrap';
const DATE_TIME_FORMAT = 'dd/MM/yyyy HH:mm';
// Cột trường chưa cấu hình độ rộng: không để bảng ép còn vài chữ một dòng (Trích yếu cao 10 dòng)
const FIELD_MIN_WIDTH = 180;

// STT · Tên file (bấm để mở) · Hồ sơ · Hộp — chung hai bảng
function leadingColumns(): IColumn[] {
    return [
        { header: 'STT', key: 'index', cellViewType: CellViewTypes.INDEX, locked: true, headerContainerStyle: 'width: 64px', cellStyle: CENTER_STYLE },
        { header: 'Tên file', field: 'fileName', clickable: true, locked: true, cellStyle: NOWRAP_STYLE },
        { header: 'Hồ sơ', field: 'profileRange', cellStyle: NOWRAP_STYLE },
        { header: 'Hộp', field: 'box', cellStyle: NOWRAP_STYLE },
    ];
}

function returnCountColumn(): IColumn {
    return {
        header: 'Lần trả',
        key: 'returnCount',
        cellViewType: CellViewTypes.CUSTOM_COMP,
        customComponent: SubmissionReturnCountCellComponent,
        locked: true,
        cellStyle: CENTER_STYLE,
    };
}

function holderColumn(): IColumn {
    return { header: 'Người giữ', key: 'holder', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: SubmissionHolderCellComponent };
}

function actionColumn(actions: ITableAction[]): IColumn {
    return {
        header: 'Thao tác',
        key: 'actions',
        cellViewType: CellViewTypes.ACTIONS,
        locked: true,
        frozen: 'right',
        headerContainerStyle: 'width: 56px; text-align: center',
        cellStyle: CENTER_STYLE,
        actions,
    };
}

// Cột thêm theo vai trò người xem: Lần trả (Data, tab Trả lại), Người giữ (quản lý)
export interface ICheckColumnOptions {
    isQaEnabled: boolean;
    showReturnCount: boolean;
    showHolder: boolean;
}

// Bảng Nhập liệu (42.9). Cột động và cột Lần trả (chỉ có ở một tab) khoá để bộ cột đổi không xoá cấu hình các cột cố định của tableKey
export function buildCheckColumns(fieldColumns: ISubmissionColumn[], options: ICheckColumnOptions, actions: ITableAction[]): IColumn<SubmissionRow>[] {
    return [
        ...leadingColumns(),
        ...fieldColumns.map((column) => ({
            header: column.name,
            key: `field-${column.documentFieldId}`,
            field: `fieldValues.${column.documentFieldId}`,
            locked: true,
            headerContainerStyle: column.width ? `width: ${column.width}px` : `min-width: ${FIELD_MIN_WIDTH}px`,
        })),
        { header: 'Kiểm', key: 'statusCheck', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: SubmissionCheckStatusCellComponent },
        ...(options.showReturnCount ? [returnCountColumn()] : []),
        ...(options.showHolder ? [holderColumn()] : []),
        ...(options.isQaEnabled ? [{ header: 'QA', key: 'statusQa', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: SubmissionQaStatusCellComponent }] : []),
        { header: 'Ký số', key: 'signed', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: SubmissionSignedCellComponent },
        { header: 'Sửa lúc', field: 'modifiedDate', cellViewType: CellViewTypes.DATE, dateFormat: DATE_TIME_FORMAT },
        actionColumn(actions),
    ];
}

// Bảng QA (42.10): không có cột động vì qa/paging không trả dữ liệu trường
export function buildQaColumns(actions: ITableAction[]): IColumn[] {
    return [
        ...leadingColumns(),
        { header: 'Người kiểm', field: 'checkedUserName' },
        { header: 'Kiểm lúc', field: 'checkedDate', cellViewType: CellViewTypes.DATE, dateFormat: DATE_TIME_FORMAT },
        { header: 'QA', key: 'statusQa', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: SubmissionQaStatusCellComponent },
        { header: 'Người QA', field: 'qaUserName' },
        { header: 'QA lúc', field: 'qaDate', cellViewType: CellViewTypes.DATE, dateFormat: DATE_TIME_FORMAT },
        actionColumn(actions),
    ];
}
