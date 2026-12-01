
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { provideRouter } from '@angular/router';
import { Dashboard } from './dashboard';
import { CourseService } from '../../admin/courses/course.service';
import { EnrollmentService } from '../../enrollments/enrollment.service';

describe('Student Dashboard', () => {
  let component: Dashboard;
  let fixture: ComponentFixture<Dashboard>;

  const mockCourseService = {
    getCourses: () => of({
      items: [],
      totalRecords: 0,
      totalPages: 0,
      pageNumber: 1,
      pageSize: 6,
    }),
  };

  const mockEnrollmentService = {
    getMyEnrollments: () => of({
      items: [],
      totalRecords: 0,
      totalPages: 0,
      pageNumber: 1,
      pageSize: 6,
    }),
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Dashboard],
      providers: [
  provideRouter([]),
  { provide: CourseService, useValue: mockCourseService },
  { provide: EnrollmentService, useValue: mockEnrollmentService },
],
    }).compileComponents();

    fixture = TestBed.createComponent(Dashboard);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create the student dashboard', () => {
    expect(component).toBeTruthy();
  });

  it('should initialize with empty courses and enrollments', () => {
    expect(component.availableCourses()).toEqual([]);
    expect(component.recentEnrollments()).toEqual([]);
  });

  it('should initialize enrollment counts to zero', () => {
    expect(component.activeEnrollmentCount()).toBe(0);
    expect(component.cancelledEnrollmentCount()).toBe(0);
    expect(component.totalEnrollmentCount()).toBe(0);
  });

  it('should finish loading successfully', () => {
    expect(component.isLoading()).toBe(false);
    expect(component.courseError()).toBe('');
    expect(component.enrollmentError()).toBe('');
  });

  it('should return correct enrollment status labels', () => {
    expect(component.statusLabel(0)).toBe('Active');
    expect(component.statusLabel(1)).toBe('Cancelled');
  });
});
