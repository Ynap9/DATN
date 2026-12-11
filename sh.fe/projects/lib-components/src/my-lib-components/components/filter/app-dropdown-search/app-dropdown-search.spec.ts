import { ComponentFixture, TestBed } from '@angular/core/testing';

import { AppDropdownSearchComponent } from './app-dropdown-search';

describe('AppDropdownSearchComponent', () => {
  let component: AppDropdownSearchComponent;
  let fixture: ComponentFixture<AppDropdownSearchComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AppDropdownSearchComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(AppDropdownSearchComponent);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
