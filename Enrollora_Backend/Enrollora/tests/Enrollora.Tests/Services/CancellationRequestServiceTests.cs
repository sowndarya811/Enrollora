
using Enrollora.Api.Data;
using Enrollora.Api.DTOs;
using Enrollora.Api.Models;
using Enrollora.Api.Repositories;
using Enrollora.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Enrollora.Tests.Services;

public class CancellationRequestServiceTests
{
    private static async Task<(SqliteConnection, ApplicationDbContext, CancellationRequestService)>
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

        var service = new CancellationRequestService(
            new Repository<CancellationRequest>(context),
            new Repository<Enrollment>(context));

        return (connection, context, service);
    }

    private static Student CreateStudent(
        string name = "Alice",
        string email = "alice@test.com")
    {
        return new Student
        {
            Name = name,
            Email = email,
            PasswordHash = "test-hash",
            Department = "Computer Science",
            Age = 21,
            CGPA = 8.5m,
            Status = StudentStatus.Approved
        };
    }

    private static Course CreateCourse(string name = "C# Programming")
    {
        return new Course
        {
            CourseName = name,
            Duration = "3 Months",
            Fees = 5000,
            Capacity = 30,
            IsActive = true
        };
    }

    private static async Task<Enrollment> AddEnrollmentAsync(
        ApplicationDbContext context,
        Student student,
        Course course,
        EnrollmentStatus status = EnrollmentStatus.Active)
    {
        var enrollment = new Enrollment
        {
            Student = student,
            Course = course,
            Status = status
        };

        context.Enrollments.Add(enrollment);
        await context.SaveChangesAsync();

        return enrollment;
    }

    private static async Task<CancellationRequest> AddCancellationRequestAsync(
        ApplicationDbContext context,
        Student student,
        Enrollment enrollment,
        CancellationStatus status = CancellationStatus.Pending)
    {
        var request = new CancellationRequest
        {
            StudentId = student.StudentId,
            EnrollmentId = enrollment.EnrollmentId,
            Reason = "Personal reasons",
            Status = status,
            RequestedAt = DateTime.UtcNow
        };

        context.CancellationRequests.Add(request);
        await context.SaveChangesAsync();

        return request;
    }

    [Fact]
    public async Task CreateAsync_CreatesRequestSuccessfully()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var student = CreateStudent();
            var course = CreateCourse();

            context.Students.Add(student);
            context.Courses.Add(course);
            await context.SaveChangesAsync();

            var enrollment = await AddEnrollmentAsync(context, student, course);

            var result = await service.CreateAsync(
                student.StudentId,
                enrollment.EnrollmentId,
                new CreateCancellationRequest { Reason = "  Personal reasons  " },
                CancellationToken.None);

            Assert.Equal(student.StudentId, result.StudentId);
            Assert.Equal(enrollment.EnrollmentId, result.EnrollmentId);
            Assert.Equal("Personal reasons", result.Reason);
            Assert.Equal(CancellationStatus.Pending, result.Status);
            Assert.Equal(1, await context.CancellationRequests.CountAsync());
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenEnrollmentDoesNotExist()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var exception = await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                service.CreateAsync(
                    1, 999,
                    new CreateCancellationRequest { Reason = "Personal" },
                    CancellationToken.None));

            Assert.Equal("Enrollment was not found.", exception.Message);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenEnrollmentBelongsToAnotherStudent()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var student = CreateStudent();
            var anotherStudent = CreateStudent("Bob", "bob@test.com");
            var course = CreateCourse();

            context.Students.AddRange(student, anotherStudent);
            context.Courses.Add(course);
            await context.SaveChangesAsync();

            var enrollment = await AddEnrollmentAsync(context, student, course);

            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                service.CreateAsync(
                    anotherStudent.StudentId,
                    enrollment.EnrollmentId,
                    new CreateCancellationRequest { Reason = "Personal" },
                    CancellationToken.None));
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenEnrollmentIsNotActive()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var student = CreateStudent();
            var course = CreateCourse();

            context.Students.Add(student);
            context.Courses.Add(course);
            await context.SaveChangesAsync();

            var enrollment = await AddEnrollmentAsync(
                context, student, course, EnrollmentStatus.Cancelled);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.CreateAsync(
                    student.StudentId,
                    enrollment.EnrollmentId,
                    new CreateCancellationRequest { Reason = "Personal" },
                    CancellationToken.None));

            Assert.Equal("Only active enrollments can be cancelled.", exception.Message);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenPendingRequestAlreadyExists()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var student = CreateStudent();
            var course = CreateCourse();

            context.Students.Add(student);
            context.Courses.Add(course);
            await context.SaveChangesAsync();

            var enrollment = await AddEnrollmentAsync(context, student, course);
            await AddCancellationRequestAsync(context, student, enrollment);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.CreateAsync(
                    student.StudentId,
                    enrollment.EnrollmentId,
                    new CreateCancellationRequest { Reason = "Another reason" },
                    CancellationToken.None));

            Assert.Equal("A pending cancellation request already exists.", exception.Message);
            Assert.Equal(1, await context.CancellationRequests.CountAsync());
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task ReviewAsync_ApprovesRequestAndCancelsEnrollment()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var student = CreateStudent();
            var course = CreateCourse();

            context.Students.Add(student);
            context.Courses.Add(course);
            await context.SaveChangesAsync();

            var enrollment = await AddEnrollmentAsync(context, student, course);
            var cancellation = await AddCancellationRequestAsync(
                context, student, enrollment);

            var result = await service.ReviewAsync(
                cancellation.CancellationRequestId,
                true,
                new ReviewCancellationRequest { AdminRemarks = "  Approved  " },
                CancellationToken.None);

            Assert.Equal(CancellationStatus.Approved, result.Status);
            Assert.Equal("Approved", result.AdminRemarks);
            Assert.NotNull(result.ReviewedAt);

            var updatedEnrollment = await context.Enrollments.FindAsync(
                enrollment.EnrollmentId);

            Assert.Equal(EnrollmentStatus.Cancelled, updatedEnrollment!.Status);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task ReviewAsync_RejectsRequestWithoutCancellingEnrollment()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var student = CreateStudent();
            var course = CreateCourse();

            context.Students.Add(student);
            context.Courses.Add(course);
            await context.SaveChangesAsync();

            var enrollment = await AddEnrollmentAsync(context, student, course);
            var cancellation = await AddCancellationRequestAsync(
                context, student, enrollment);

            var result = await service.ReviewAsync(
                cancellation.CancellationRequestId,
                false,
                new ReviewCancellationRequest { AdminRemarks = "Not approved" },
                CancellationToken.None);

            Assert.Equal(CancellationStatus.Rejected, result.Status);
            Assert.Equal("Not approved", result.AdminRemarks);
            Assert.NotNull(result.ReviewedAt);

            var updatedEnrollment = await context.Enrollments.FindAsync(
                enrollment.EnrollmentId);

            Assert.Equal(EnrollmentStatus.Active, updatedEnrollment!.Status);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task ReviewAsync_Throws_WhenRequestDoesNotExist()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var exception = await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                service.ReviewAsync(
                    999,
                    true,
                    new ReviewCancellationRequest(),
                    CancellationToken.None));

            Assert.Equal("Cancellation request was not found.", exception.Message);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task ReviewAsync_Throws_WhenRequestWasAlreadyReviewed()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var student = CreateStudent();
            var course = CreateCourse();

            context.Students.Add(student);
            context.Courses.Add(course);
            await context.SaveChangesAsync();

            var enrollment = await AddEnrollmentAsync(context, student, course);
            var cancellation = await AddCancellationRequestAsync(
                context, student, enrollment, CancellationStatus.Approved);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.ReviewAsync(
                    cancellation.CancellationRequestId,
                    false,
                    new ReviewCancellationRequest(),
                    CancellationToken.None));

            Assert.Equal("This request has already been reviewed.", exception.Message);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task GetAllAsync_ReturnsAllRequests()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var student = CreateStudent();
            var course = CreateCourse();

            context.Students.Add(student);
            context.Courses.Add(course);
            await context.SaveChangesAsync();

            var enrollment = await AddEnrollmentAsync(context, student, course);
            await AddCancellationRequestAsync(context, student, enrollment);

            var result = await service.GetAllAsync(
                new CancellationQuery(), CancellationToken.None);

            Assert.Equal(1, result.TotalRecords);
            Assert.Single(result.Items);
            Assert.Equal(student.Name, result.Items[0].StudentName);
            Assert.Equal(course.CourseName, result.Items[0].CourseName);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task GetMineAsync_ReturnsOnlyCurrentStudentRequests()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var student1 = CreateStudent();
            var student2 = CreateStudent("Bob", "bob@test.com");
            var course = CreateCourse();

            context.Students.AddRange(student1, student2);
            context.Courses.Add(course);
            await context.SaveChangesAsync();

            var enrollment1 = await AddEnrollmentAsync(context, student1, course);
            var enrollment2 = await AddEnrollmentAsync(context, student2, course);

            await AddCancellationRequestAsync(context, student1, enrollment1);
            await AddCancellationRequestAsync(context, student2, enrollment2);

            var result = await service.GetMineAsync(
                student1.StudentId,
                new CancellationQuery(),
                CancellationToken.None);

            Assert.Equal(1, result.TotalRecords);
            Assert.All(result.Items, x => Assert.Equal(student1.StudentId, x.StudentId));
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task GetAllAsync_FiltersBySearch()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var student1 = CreateStudent("Alice", "alice@test.com");
            var student2 = CreateStudent("Bob", "bob@test.com");
            var course = CreateCourse();

            context.Students.AddRange(student1, student2);
            context.Courses.Add(course);
            await context.SaveChangesAsync();

            var enrollment1 = await AddEnrollmentAsync(context, student1, course);
            var enrollment2 = await AddEnrollmentAsync(context, student2, course);

            await AddCancellationRequestAsync(context, student1, enrollment1);
            await AddCancellationRequestAsync(context, student2, enrollment2);

            var result = await service.GetAllAsync(
                new CancellationQuery { Search = "Alice" },
                CancellationToken.None);

            Assert.Equal(1, result.TotalRecords);
            Assert.Equal("Alice", result.Items[0].StudentName);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task GetAllAsync_FiltersByCourseId()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var student = CreateStudent();
            var course1 = CreateCourse("C# Programming");
            var course2 = CreateCourse("Java Programming");

            context.Students.Add(student);
            context.Courses.AddRange(course1, course2);
            await context.SaveChangesAsync();

            var enrollment1 = await AddEnrollmentAsync(context, student, course1);
            var enrollment2 = await AddEnrollmentAsync(context, student, course2);

            await AddCancellationRequestAsync(context, student, enrollment1);
            await AddCancellationRequestAsync(context, student, enrollment2);

            var result = await service.GetAllAsync(
                new CancellationQuery { CourseId = course1.CourseId },
                CancellationToken.None);

            Assert.Equal(1, result.TotalRecords);
            Assert.Equal(course1.CourseName, result.Items[0].CourseName);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task GetAllAsync_FiltersByStatus()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var student = CreateStudent();
            var course = CreateCourse();

            context.Students.Add(student);
            context.Courses.Add(course);
            await context.SaveChangesAsync();

            var enrollment1 = await AddEnrollmentAsync(context, student, course);
            var enrollment2 = await AddEnrollmentAsync(context, student, course);

            await AddCancellationRequestAsync(
                context, student, enrollment1, CancellationStatus.Pending);

            await AddCancellationRequestAsync(
                context, student, enrollment2, CancellationStatus.Rejected);

            var result = await service.GetAllAsync(
                new CancellationQuery { Status = CancellationStatus.Pending },
                CancellationToken.None);

            Assert.Equal(1, result.TotalRecords);
            Assert.All(result.Items,
                x => Assert.Equal(CancellationStatus.Pending, x.Status));
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task GetAllAsync_SupportsPagination()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var student = CreateStudent();
            var course = CreateCourse();

            context.Students.Add(student);
            context.Courses.Add(course);
            await context.SaveChangesAsync();

            for (var i = 0; i < 3; i++)
            {
                var enrollment = await AddEnrollmentAsync(context, student, course);
                await AddCancellationRequestAsync(context, student, enrollment);
            }

            var result = await service.GetAllAsync(
                new CancellationQuery { PageNumber = 2, PageSize = 2 },
                CancellationToken.None);

            Assert.Equal(3, result.TotalRecords);
            Assert.Equal(2, result.TotalPages);
            Assert.Single(result.Items);
            Assert.Equal(2, result.PageNumber);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }
}
