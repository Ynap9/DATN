export interface IViewBusinessRule {
    id: number;
    group: string;
    groupName: string;
    code: string;
    name: string;
    value: number | null;
    unit: string | null;
    dayType: number | null;
    basis: string | null;
    modifiedDate: string | null;
}

export interface IFindBusinessRule {
    group?: string;
    keyword?: string;
}
