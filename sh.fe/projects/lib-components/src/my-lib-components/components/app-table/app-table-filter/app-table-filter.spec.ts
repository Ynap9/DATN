import { ComponentFixture, TestBed } from '@angular/core/testing';

import { AppTableFilterComponent } from './app-table-filter';

describe('AppTableFilterComponent', () => {
  let component: AppTableFilterComponent;
  let fixture: ComponentFixture<AppTableFilterComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AppTableFilterComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(AppTableFilterComponent);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
