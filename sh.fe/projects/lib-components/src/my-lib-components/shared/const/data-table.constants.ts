export const CellViewTypes = {
    INDEX: 'INDEX',
    DATE: 'DATE',
    CURRENCY: 'CURRENCY',
    NUMBER: 'NUMBER',
    CHECKBOX: 'CHECKBOX',
    SWITCH: 'SWITCH',
    LINK_BLANK: 'LINK_BLANK',
    STATUS: 'STATUS',
    ACTIONS: 'ACTIONS',
    CUSTOM_COMP: 'CUSTOM_COMP',
    PROGRESS: 'PROGRESS',
    BADGE: 'BADGE',
} as const;

export type CellViewType = (typeof CellViewTypes)[keyof typeof CellViewTypes];

export const TableEventTypes = {
    CELL_CLICK: 'cellClick',
    HEADER_CHECKBOX: 'headerCheckbox',
    // Mở / đóng dòng khi bảng có template #expandedRow
    ROW_EXPAND: 'rowExpand',
    ROW_COLLAPSE: 'rowCollapse',
} as const;
