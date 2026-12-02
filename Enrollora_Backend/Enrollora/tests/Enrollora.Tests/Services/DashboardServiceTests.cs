
using Enrollora.Api.Data;
using Enrollora.Api.Models;
using Enrollora.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Enrollora.Tests.Services;

public class DashboardServiceTests
{
    private static async Task<(SqliteConnection, ApplicationDbContext, DashboardService)>
        CreateServiceAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new ApplicationDbContext(options);
        await context.Database.EnsureCreatedAsync();

        await context.Database.ExecuteSqlRawAsync(
            "PRAGMA ignore_check_constraints = ON;");

        var service = new DashboardService(context);

        return (connection, context, service);
    }

    private static Student CreateStudent(
        string name,
        string email,
        decimal cgpa,
        StudentStatus status)
    {
        return new Student
        {
            Name = name,
            Email = email,
            PasswordHash = "test-hash",
            Department = "Computer Science",
            Age = 21,
            CGPA = cgpa,
            Status = status
        };
    }

    private static Course CreateCourse(
        string name,
        int capacity,
        bool isActive = true)
    {
        return new Course
        {
            CourseName = name,
            Duration = "3 Months",
            Fees = 5000,
            Capacity = capacity,
            IsActive = isActive
        };
    }

    private static async Task AddEnrollmentAsync(
        ApplicationDbContext context,
        Student student,
        Course course,
        EnrollmentStatus status)
    {
        context.Enrollments.Add(new Enrollment
        {
            StudentId = student.StudentId,
            CourseId = course.CourseId,
            Status = status
        });

        await context.SaveChangesAsync();
    }

    [Fact]
    public async Task GetSummaryAsync_ReturnsZeroValues_WhenDatabaseIsEmpty()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var result = await service.GetSummaryAsync(CancellationToken.None);

            Assert.Equal(0, result.TotalStudents);
            Assert.Equal(0, result.PendingApprovals);
            Assert.Equal(0, result.ApprovedStudents);
            Assert.Equal(0, result.RejectedStudents);
            Assert.Equal(0, result.TotalCourses);
            Assert.Equal(0, result.ActiveCourses);
            Assert.Equal(0, result.ActiveEnrollments);
            Assert.Equal(0, result.CancelledEnrollments);
            Assert.Equal(0, result.PendingCancellationRequests);
            Assert.Equal(0m, result.AverageCgpa);
            Assert.Equal(0, result.TotalAvailableSeats);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task GetSummaryAsync_ReturnsCorrectStudentCounts()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            context.Students.AddRange(
                CreateStudent("Alice", "alice@test.com", 8.5m, StudentStatus.Approved),
                CreateStudent("Bob", "bob@test.com", 7.5m, StudentStatus.Pending),
                CreateStudent("Charlie", "charlie@test.com", 9.0m, StudentStatus.Approved),
                CreateStudent("David", "david@test.com", 6.5m, StudentStatus.Rejected));

            await context.SaveChangesAsync();

            var result = await service.GetSummaryAsync(CancellationToken.None);

            Assert.Equal(4, result.TotalStudents);
            Assert.Equal(1, result.PendingApprovals);
            Assert.Equal(2, result.ApprovedStudents);
            Assert.Equal(1, result.RejectedStudents);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task GetSummaryAsync_ReturnsCorrectCourseCounts()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            context.Courses.AddRange(
                CreateCourse("C# Programming", 30, true),
                CreateCourse("Java Programming", 25, true),
                CreateCourse("Python Programming", 20, false));

            await context.SaveChangesAsync();

            var result = await service.GetSummaryAsync(CancellationToken.None);

            Assert.Equal(3, result.TotalCourses);
            Assert.Equal(2, result.ActiveCourses);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task GetSummaryAsync_ReturnsCorrectEnrollmentCounts()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var student = CreateStudent(
                "Alice", "alice@test.com", 8.5m, StudentStatus.Approved);

            var course = CreateCourse("C# Programming", 30);

            context.Students.Add(student);
            context.Courses.Add(course);
            await context.SaveChangesAsync();

            await AddEnrollmentAsync(
                context, student, course, EnrollmentStatus.Active);

            await AddEnrollmentAsync(
                context, student, course, EnrollmentStatus.Active);

            await AddEnrollmentAsync(
                context, student, course, EnrollmentStatus.Cancelled);

            var result = await service.GetSummaryAsync(CancellationToken.None);

            Assert.Equal(2, result.ActiveEnrollments);
            Assert.Equal(1, result.CancelledEnrollments);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task GetSummaryAsync_ReturnsCorrectPendingCancellationCount()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var student = CreateStudent(
                "Alice", "alice@test.com", 8.5m, StudentStatus.Approved);

            var course = CreateCourse("C# Programming", 30);

            context.Students.Add(student);
            context.Courses.Add(course);
            await context.SaveChangesAsync();

            var enrollment1 = new Enrollment
            {
                StudentId = student.StudentId,
                CourseId = course.CourseId,
                Status = EnrollmentStatus.Active
            };

            var enrollment2 = new Enrollment
            {
                StudentId = student.StudentId,
                CourseId = course.CourseId,
                Status = EnrollmentStatus.Active
            };

            context.Enrollments.AddRange(enrollment1, enrollment2);
            await context.SaveChangesAsync();

            context.CancellationRequests.AddRange(
                new CancellationRequest
                {
                    StudentId = student.StudentId,
                    EnrollmentId = enrollment1.EnrollmentId,
                    Reason = "Personal reason",
                    Status = CancellationStatus.Pending
                },
                new CancellationRequest
                {
                    StudentId = student.StudentId,
                    EnrollmentId = enrollment2.EnrollmentId,
                    Reason = "Other reason",
                    Status = CancellationStatus.Approved
                });

            await context.SaveChangesAsync();

            var result = await service.GetSummaryAsync(CancellationToken.None);

            Assert.Equal(1, result.PendingCancellationRequests);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task GetSummaryAsync_CalculatesAverageCgpa()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            context.Students.AddRange(
                CreateStudent("Alice", "alice@test.com", 8.5m, StudentStatus.Approved),
                CreateStudent("Bob", "bob@test.com", 7.5m, StudentStatus.Pending),
                CreateStudent("Charlie", "charlie@test.com", 9.0m, StudentStatus.Rejected));

            await context.SaveChangesAsync();

            var result = await service.GetSummaryAsync(CancellationToken.None);

            Assert.Equal(8.33m, result.AverageCgpa);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task GetSummaryAsync_CalculatesAvailableSeats_ForActiveCourses()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var student1 = CreateStudent(
                "Alice", "alice@test.com", 8.5m, StudentStatus.Approved);

            var student2 = CreateStudent(
                "Bob", "bob@test.com", 7.5m, StudentStatus.Approved);

            var student3 = CreateStudent(
                "Charlie", "charlie@test.com", 9.0m, StudentStatus.Approved);

            var course1 = CreateCourse("C# Programming", 3, true);
            var course2 = CreateCourse("Java Programming", 2, true);
            var inactiveCourse = CreateCourse("Python Programming", 10, false);

            context.Students.AddRange(student1, student2, student3);
            context.Courses.AddRange(course1, course2, inactiveCourse);
            await context.SaveChangesAsync();

            await AddEnrollmentAsync(
                context, student1, course1, EnrollmentStatus.Active);

            await AddEnrollmentAsync(
                context, student2, course1, EnrollmentStatus.Active);

            await AddEnrollmentAsync(
                context, student3, course1, EnrollmentStatus.Active);

            await AddEnrollmentAsync(
                context, student1, course2, EnrollmentStatus.Active);

            await AddEnrollmentAsync(
                context, student2, course2, EnrollmentStatus.Cancelled);

            var result = await service.GetSummaryAsync(CancellationToken.None);

            // Course 1: 3 capacity - 3 active = 0
            // Course 2: 2 capacity - 1 active = 1
            // Inactive course is excluded.
            Assert.Equal(1, result.TotalAvailableSeats);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task GetSummaryAsync_DoesNotReturnNegativeAvailableSeats()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var student1 = CreateStudent(
                "Alice", "alice@test.com", 8.5m, StudentStatus.Approved);

            var student2 = CreateStudent(
                "Bob", "bob@test.com", 7.5m, StudentStatus.Approved);

            var course = CreateCourse("C# Programming", 1);

            context.Students.AddRange(student1, student2);
            context.Courses.Add(course);
            await context.SaveChangesAsync();

            await AddEnrollmentAsync(
                context, student1, course, EnrollmentStatus.Active);

            await AddEnrollmentAsync(
                context, student2, course, EnrollmentStatus.Active);

            var result = await service.GetSummaryAsync(CancellationToken.None);

            Assert.Equal(0, result.TotalAvailableSeats);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }
}
