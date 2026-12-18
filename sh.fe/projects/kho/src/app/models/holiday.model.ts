export interface IViewHoliday {
    id: number;
    fromDate: string;
    toDate: string;
    dayCount: number;
    name: string;
    kind: number;
    source: number;
    holidayRuleId: number | null;
}

export interface IViewHolidayYear {
    year: number;
    // null: năm chưa có lịch
    status: number | null;
    generatedDate: string | null;
    confirmedByName: string | null;
    confirmedDate: string | null;
    items: IViewHoliday[];
}

export interface ISaveHoliday {
    // Chỉ cần khi thêm
    year?: number;
    fromDate: string;
    toDate: string;
    name: string;
    kind: number;
}

export interface IViewHolidayRule {
    id: number;
    name: string;
    calendarType: number;
    day: number;
    month: number;
    dayCount: number;
    fromYear: number;
    note: string | null;
    isActive: boolean;
}

export type ISaveHolidayRule = Omit<IViewHolidayRule, 'id'>;

export interface IHolidaySetting {
    // dd/MM
    runDate: string;
    compensatoryEnabled: boolean;
    notifyRoleName: string;
}
