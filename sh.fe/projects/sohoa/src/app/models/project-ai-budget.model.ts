export interface ISaveProjectAiBudget {
    // null = không giới hạn
    tokenLimit: number | null;
}

export interface IViewProjectAiBudget extends ISaveProjectAiBudget {
    projectId: number;
    usedTokens: number;
    readCount: number;
    failedCount: number;
    averageTokens: number;
    isExhausted: boolean;
}
