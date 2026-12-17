import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { BaseComponent, CellViewTypes, DataTable, IColumn, ITableBadge, ITableEvent, PageHeader, SharedImports, StatusBadge } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { TabsModule } from 'primeng/tabs';
import { finalize } from 'rxjs';
import { IViewAgencyAccount, IViewAgencyDetail } from '@/models/agency.model';
import { AgencyService } from '@/services/agency.service';
import { SharedService } from '@/services/shared.service';
import { UserService } from '@/services/user.service';
import { AGENCY_STATUS, AGENCY_STATUSES, AGENCY_URL } from '@/shared/constants/category.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { AgencyAccountFormComponent } from '../agency-account-form/agency-account-form.component';
import { AgencyFormComponent } from '../agency-form/agency-form.component';

const AGENCY_TABS = {
    ACCOUNTS: 'accounts',
    FONDS: 'fonds',
    REGISTRATIONS: 'registrations',
} as const;

const ACCOUNT_ACTIONS = {
    DELETE: 'delete',
} as const;

type AccountRow = IViewAgencyAccount & { statusLabel: string };

// Chi tiết cơ quan nộp: thông tin, tab Tài khoản (cấp / xoá tài khoản cơ quan nộp); tab Phông và Đăng ký nộp chờ module sau
@Component({
    selector: 'app-agency-detail',
    imports: [SharedImports, DataTable, PageHeader, StatusBadge, TabsModule],
    templateUrl: './agency-detail.component.html',
})
export class AgencyDetailComponent extends BaseComponent {
    private readonly _agencyService = inject(AgencyService);
    private readonly _userService = inject(UserService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly canUpdate = this._sharedService.isGranted(PermissionConstants.FUNCTION_AGENCY_UPDATE);
    readonly canDeleteUser = this._sharedService.isGranted(PermissionConstants.FUNCTION_USER_DELETE);
    readonly tabs = AGENCY_TABS;
    readonly activeStatus = AGENCY_STATUS.ACTIVE;

    agencyId = Number(this._activatedRoute.snapshot.paramMap.get('id'));
    agency: IViewAgencyDetail | null = null;
    statusBadge: ITableBadge | null = null;
    breadcrumbs: MenuItem[] = [{ label: 'Danh mục' }, { label: 'Cơ quan nộp', routerLink: AGENCY_URL }];
    activeTab: string = AGENCY_TABS.ACCOUNTS;
    accounts: AccountRow[] = [];
    loadingAccounts = false;

    readonly accountColumns: IColumn<AccountRow>[] = [
        { header: 'Tên đăng nhập', field: 'userName', cellStyle: 'font-weight: 600' },
        { header: 'Họ tên', field: 'fullName' },
        { header: 'Email', field: 'email' },
        {
            header: 'Trạng thái',
            field: 'statusLabel',
            cellViewType: CellViewTypes.STATUS,
            statusSeverity: (row) => (row.isLocked ? 'danger' : 'success'),
        },
        ...(this.canDeleteUser
            ? [
                  {
                      header: 'Thao tác',
                      cellViewType: CellViewTypes.ACTIONS,
                      headerContainerStyle: 'width: 100px; text-align: center',
                      actions: [{ type: ACCOUNT_ACTIONS.DELETE, label: 'Xóa tài khoản', icon: 'pi pi-trash', severity: 'danger' as const }],
                  },
              ]
            : []),
    ];

    override ngOnInit(): void {
        this.loadAgency();
        this.loadAccounts();
    }

    loadAgency() {
        this.loading = true;
        this._agencyService
            .findById(this.agencyId)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) {
                    this.router.navigate([AGENCY_URL]);
                    return;
                }
                this.agency = res.data;
                const status = AGENCY_STATUSES.find((item) => item.value === res.data.status);
                this.statusBadge = { label: status?.label ?? String(res.data.status), tone: status?.tone ?? 'gray' };
                this.breadcrumbs = [{ label: 'Danh mục' }, { label: 'Cơ quan nộp', routerLink: AGENCY_URL }, { label: res.data.name }];
            });
    }

    loadAccounts() {
        this.loadingAccounts = true;
        this._agencyService
            .findAccounts(this.agencyId)
            .pipe(
                finalize(() => (this.loadingAccounts = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) {
                    this.accounts = res.data.map((account) => ({ ...account, statusLabel: account.isLocked ? 'Đã khóa' : 'Hoạt động' }));
                }
            });
    }

    onTabChange(value: string | number | undefined) {
        this.activeTab = String(value);
    }

    openEditForm() {
        this._dialogService
            .open(AgencyFormComponent, { header: 'Sửa cơ quan nộp', width: '44rem', modal: true, closable: true, data: { agencyId: this.agencyId } })
            ?.onClose.subscribe((changed) => changed && this.loadAgency());
    }

    openAccountForm() {
        this._dialogService
            .open(AgencyAccountFormComponent, { header: 'Cấp tài khoản cơ quan nộp', width: '40rem', modal: true, closable: true, data: { agencyId: this.agencyId } })
            ?.onClose.subscribe((changed) => {
                if (changed) {
                    this.loadAccounts();
                    this.loadAgency();
                }
            });
    }

    onAccountAction(event: ITableEvent<AccountRow>) {
        if (event.type === ACCOUNT_ACTIONS.DELETE) {
            this.confirmDeleteAccount(event.row!);
        }
    }

    // Xoá qua API người dùng có sẵn; tài khoản đã xoá không còn tính vào cơ quan
    private confirmDeleteAccount(account: AccountRow) {
        this.confirmDelete({ header: 'Xóa tài khoản', message: `Xóa tài khoản ${account.userName}? Người này sẽ không đăng nhập được nữa.` }, () => {
            this._userService
                .delete(account.userId)
                .pipe(takeUntilDestroyed(this._destroyRef))
                .subscribe((res) => {
                    if (this.isResponseSucceed(res, true, 'Đã xóa tài khoản')) {
                        this.loadAccounts();
                        this.loadAgency();
                    }
                });
        });
    }
}
