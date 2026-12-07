import { IBaseRequestPaging } from '@/shared/models/request-paging.base.models';

export interface IFindPagingProjectMember extends IBaseRequestPaging {
    documentTypeId: number;
    role?: string;
    managedByUserId?: string;
    isActive?: boolean;
}

export interface IViewProjectMember {
    id: number;
    projectId: number;
    documentTypeId: number;
    userId: string;
    userName: string;
    fullName: string | null;
    role: string;
    // Giá trị cũ BE còn trả; Leader quản lý cả cặp nên FE không hiển thị
    managedByUserId: string | null;
    managedByFullName: string | null;
    sourceStaffGroupId: number | null;
    sourceStaffGroupName: string | null;
    isActive: boolean;
    companyPrice: number | null;
    actualPrice: number | null;
    createdDate: string | null;
    heldTicketCount: number;
}

export interface IFindMemberCandidate extends IBaseRequestPaging {
    documentTypeId: number;
    role: string;
    staffGroupId?: number;
}

export interface IMemberCandidate {
    userId: string;
    userName: string;
    fullName: string | null;
    email: string;
}

export interface IAddProjectLeader {
    documentTypeId: number;
    userIds: string[];
}

export interface IAddMemberItem {
    userId: string;
    role: string;
}

// Đơn giá áp chung cho mọi người được thêm; bỏ trống = chưa đặt. Leader chỉ gửi actualPrice (BE 809 nếu gửi companyPrice)
export interface IAddProjectMember {
    documentTypeId: number;
    users: IAddMemberItem[];
    staffGroupIds: number[];
    companyPrice?: number;
    actualPrice?: number;
}

export interface ISkippedMember {
    userId: string;
    fullName: string | null;
    reason: string;
}

export interface IAddProjectMemberResult {
    addedCount: number;
    added: IViewProjectMember[];
    skipped: ISkippedMember[];
}

export interface IUpdateMemberPriceItem {
    memberId: number;
    companyPrice?: number;
    actualPrice?: number;
}

export interface IUpdateMemberPrices {
    items: IUpdateMemberPriceItem[];
}

export interface IUpdateMemberPricesResult {
    updatedCount: number;
    members: IViewProjectMember[];
}

// clearManager là trường bắt buộc của DTO BE nhưng bị bỏ qua: luôn gửi false
export interface IUpdateProjectMember {
    managedByUserId?: string;
    clearManager: boolean;
    isActive?: boolean;
}

export interface IRemoveProjectMemberResult {
    revokedDocumentCount: number;
    keptDocumentCount: number;
    cancelledAssignmentTicketIds: number[];
    cancelledQaTicketIds: number[];
    // BE luôn trả 0, FE không dùng
    unmanagedMemberCount: number;
}
