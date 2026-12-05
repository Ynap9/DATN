import { Component, input, output } from '@angular/core';
import { SelectButtonModule } from 'primeng/selectbutton';
import { SharedImports } from '@/shared/import.shared';
import { HOME_RANGE_OPTIONS, HomeRange } from '../home.constants';

@Component({
    selector: 'app-home-header',
    imports: [SharedImports, SelectButtonModule],
    templateUrl: './home-header.component.html',
    styleUrl: './home-header.component.scss',
})
export class HomeHeaderComponent {
    range = input.required<HomeRange>();
    rangeChange = output<HomeRange>();
    refresh = output<void>();

    readonly rangeOptions = HOME_RANGE_OPTIONS;
}
