
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';

import { EnrollmentListComponent } from './enrollment-list';
import { EnrollmentService } from '../../enrollment.service';
import { CourseService } from '../../../admin/courses/course.service';

describe('EnrollmentListComponent', () => {
  let component: EnrollmentListComponent;
  let fixture: ComponentFixture<EnrollmentListComponent>;

  const mockEnrollmentService = {
    getEnrollments: () =>
      of({
        items: [],
        totalRecords: 0,
        totalPages: 0,
        pageNumber: 1,
        pageSize: 10,
      }),
  };

  const mockCourseService = {
    getCourses: () =>
      of({
        items: [],
        totalRecords: 0,
        totalPages: 0,
        pageNumber: 1,
        pageSize: 100,
      }),
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [EnrollmentListComponent],
      providers: [
        {
          provide: EnrollmentService,
          useValue: mockEnrollmentService,
        },
        {
          provide: CourseService,
          useValue: mockCourseService,
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(EnrollmentListComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should load an empty enrollment list', () => {
    expect(component.enrollments()).toEqual([]);
    expect(component.totalRecords()).toBe(0);
    expect(component.isLoading()).toBe(false);
  });

  it('should load an empty course list', () => {
    expect(component.courses()).toEqual([]);
  });

  it('should clear filters', () => {
    component.searchTerm.set('Test');
    component.clearFilters();

    expect(component.searchTerm()).toBe('');
    expect(component.pageNumber()).toBe(1);
  });
});
