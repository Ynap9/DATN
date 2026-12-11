export interface ISaveProjectAiConfig {
    aiMode: string;
    primaryModelId: number;
    fallbackModelId: number | null;
    promptTemplateId: number | null;
    paramsOverrideJson: string | null;
    extraInstruction: string | null;
    pageRuleJson: string | null;
    parallelLimit: number | null;
}

export interface IViewProjectAiConfig extends ISaveProjectAiConfig {
    id: number;
    projectId: number;
    documentTypeId: number;
    createdDate: string | null;
    modifiedDate: string | null;
}
