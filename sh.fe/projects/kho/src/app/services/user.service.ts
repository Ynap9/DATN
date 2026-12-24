import { SKIP_ERROR_TOAST } from "@/core/http/http-context";
import { HttpClient, HttpContext } from "@angular/common/http";
import { inject, Injectable } from "@angular/core";
import { IChangePassword, ICreateUser, IFindPagingUser, IUpdateMyProfile, IUpdateRoleUser, IViewMe, IViewUser } from "@/models/user.model";
import { IBaseResponse, IBaseResponsePaging, IBaseResponseWithData } from "@app/ui";
import { apiUrl } from "@/shared/utils/api-url";

@Injectable({
  providedIn: 'root'
})
export class UserService {
    api = apiUrl('auth/user');
    http = inject(HttpClient);

    getMe() {
        const context = new HttpContext().set(SKIP_ERROR_TOAST, true);
        return this.http.get<IBaseResponseWithData<IViewMe>>(`${this.api}/me`, { context });
    }

    findPaging(query: IFindPagingUser) {
        return this.http.get<IBaseResponsePaging<IViewUser>>(`${this.api}/paging`, { params: { ...query } });
    }

    create(body: ICreateUser) {
        return this.http.post<IBaseResponse>(this.api, body);
    }

    updateMyProfile(body: IUpdateMyProfile) {
        return this.http.put<IBaseResponse>(this.api, body);
    }

    changePassword(body: IChangePassword) {
        return this.http.put<IBaseResponse>(`${this.api}/change-password`, body);
    }

    delete(userId: string) {
        return this.http.delete<IBaseResponse>(`${this.api}/${userId}`);
    }

    updateRole(body: IUpdateRoleUser) {
        return this.http.put<IBaseResponse>(`${this.api}/role`, body);
    }
}
