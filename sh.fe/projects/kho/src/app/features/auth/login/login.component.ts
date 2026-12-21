import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { PasswordModule } from 'primeng/password';
import { ToastModule } from 'primeng/toast';
import { AppInputTextComponent, Utils, SharedImports, BaseComponent } from '@app/ui';
import { AuthService } from '@/core/auth/service/auth.service';
import { AuthConstants } from '@/shared/constants/auth.constants';
import { READER_REGISTER_URL } from '@/shared/constants/usage.constants';

@Component({
    selector: 'app-login',
    imports: [CommonModule, RouterLink, ReactiveFormsModule, ButtonModule, PasswordModule, ToastModule, AppInputTextComponent,SharedImports],
    templateUrl: './login.component.html',
    styleUrl: './login.component.scss',
})
export class LoginComponent extends BaseComponent  {
    private readonly _authService = inject(AuthService);

    override form = new FormGroup({
        username: new FormControl('', [Validators.required]),
        password: new FormControl('', [Validators.required])
    });
    override loading: boolean = false;
    redirectUri: string | null | undefined = ''
    readonly readerRegisterUrl = READER_REGISTER_URL;

    override ValidationMessages: Record<string, Record<string, string>> = {
        username: {
            required: 'Không được bỏ trống'
        },
        password: {
            required: 'Không được bỏ trống'
        }
    };

    override ngOnInit(): void {
        this._activatedRoute.queryParamMap.subscribe((params) => {
            this.redirectUri = params.get('redirect_uri') || '/';
            Utils.setSessionStorage(AuthConstants.REDIRECT_URI_AFTER_LOGIN, this.redirectUri)
        });
    }

    onSubmit() {
        if (this.isFormInvalid()) return;

        this.loading = true;

        this._authService
            .login(this.form.value.username!, this.form.value.password!)
            .subscribe({
                next: (res) => {
                    
                },
                error: (resErr) => {
                    this._messageService.add({
                        severity: 'error',
                        detail: resErr?.error?.error_description || 'Có sự cố xảy ra. Vui lòng thử lại sau',
                        life: 4000
                    });
                }
            })
            .add(() => {
                this.loading = false;
            });
    }

    focusPassword(): void {
        document.getElementById('password')?.focus();
    }

    focusLogin(): void {
        document.getElementById('login')?.focus();
    }
}
