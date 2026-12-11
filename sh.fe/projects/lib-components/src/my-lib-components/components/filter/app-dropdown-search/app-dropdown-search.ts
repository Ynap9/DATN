import { Component, EventEmitter, Input, Output } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { SelectModule } from 'primeng/select';
import { AppInputSearchComponent } from '../app-input-search/app-input-search';

@Component({
    selector: 'app-dropdown-search',
    imports: [FormsModule, SelectModule, AppInputSearchComponent],
    templateUrl: './app-dropdown-search.html',
    styleUrl: './app-dropdown-search.scss',
})
export class AppDropdownSearchComponent {
    @Input() filterArray: any[];
    @Input() dataFilter: {
        keyword: string;
        keywordType: string;
    };
    @Input() optionLabel: string = "name";
    @Input() optionValue: string = "field";

    @Output() _onChange = new EventEmitter<object>();

    onChange() {
        const emitValue = {
            [this.dataFilter.keywordType]: this.dataFilter.keyword
        };
        this._onChange.emit(emitValue);
    }
}
