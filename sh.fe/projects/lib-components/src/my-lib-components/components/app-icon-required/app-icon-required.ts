import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
    selector: 'app-icon-required',
    imports: [CommonModule],
    templateUrl: './app-icon-required.html',
    styleUrl: './app-icon-required.scss',
})
export class AppIconRequiredComponent {
    @Input() isShow: boolean = true
}
