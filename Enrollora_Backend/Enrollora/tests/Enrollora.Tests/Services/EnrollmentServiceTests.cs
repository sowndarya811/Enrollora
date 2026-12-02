
using Enrollora.Api.Data;
using Enrollora.Api.DTOs;
using Enrollora.Api.Models;
using Enrollora.Api.Repositories;
using Enrollora.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Enrollora.Tests.Services;

public class EnrollmentServiceTests
{
    private static async Task<(SqliteConnection, ApplicationDbContext, EnrollmentService)>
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

        var service = new EnrollmentService(
            context,
            new Repository<Enrollment>(context),
            new Repository<Student>(context),
            new Repository<Course>(context));

        return (connection, context, service);
    }

    private static Student CreateStudent(
        string name = "Alice",
        string email = "alice@test.com",
        StudentStatus status = StudentStatus.Approved)
    {
        return new Student
        {
            Name = name,
            Email = email,
            PasswordHash = "test-hash",
            Department = "Computer Science",
            Age = 21,
            CGPA = 8.5m,
            Status = status
        };
    }

    private static Course CreateCourse(
        string name = "C# Programming",
        int capacity = 30,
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
        EnrollmentStatus status = EnrollmentStatus.Active)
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
    public async Task CreateAsync_CreatesEnrollmentSuccessfully()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var student = CreateStudent();
            var course = CreateCourse();

            context.Students.Add(student);
            context.Courses.Add(course);
            await context.SaveChangesAsync();

            var result = await service.CreateAsync(
                student.StudentId, course.CourseId, CancellationToken.None);

            Assert.Equal(student.StudentId, result.StudentId);
            Assert.Equal(student.Name, result.StudentName);
            Assert.Equal(course.CourseId, result.CourseId);
            Assert.Equal(course.CourseName, result.CourseName);
            Assert.Equal(EnrollmentStatus.Active, result.Status);

            Assert.Equal(1, await context.Enrollments.CountAsync());
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenStudentDoesNotExist()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var exception = await Assert.ThrowsAsync<KeyNotFoundException>(
                () => service.CreateAsync(999, 1, CancellationToken.None));

            Assert.Equal("Student was not found.", exception.Message);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task CreateAsync_RejectsUnapprovedStudent()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var student = CreateStudent(status: StudentStatus.Pending);
            var course = CreateCourse();

            context.Students.Add(student);
            context.Courses.Add(course);
            await context.SaveChangesAsync();

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.CreateAsync(
                    student.StudentId, course.CourseId, CancellationToken.None));

            Assert.Equal("Only approved students can enroll.", exception.Message);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenCourseDoesNotExist()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var student = CreateStudent();
            context.Students.Add(student);
            await context.SaveChangesAsync();

            var exception = await Assert.ThrowsAsync<KeyNotFoundException>(
                () => service.CreateAsync(
                    student.StudentId, 999, CancellationToken.None));

            Assert.Equal("Course was not found.", exception.Message);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task CreateAsync_RejectsInactiveCourse()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var student = CreateStudent();
            var course = CreateCourse(isActive: false);

            context.Students.Add(student);
            context.Courses.Add(course);
            await context.SaveChangesAsync();

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.CreateAsync(
                    student.StudentId, course.CourseId, CancellationToken.None));

            Assert.Equal(
                "This course is not available for enrollment.",
                exception.Message);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task CreateAsync_RejectsDuplicateActiveEnrollment()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var student = CreateStudent();
            var course = CreateCourse();

            context.Students.Add(student);
            context.Courses.Add(course);
            await context.SaveChangesAsync();

            await AddEnrollmentAsync(context, student, course);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.CreateAsync(
                    student.StudentId, course.CourseId, CancellationToken.None));

            Assert.Equal(
                "You already have an active enrollment in this course.",
                exception.Message);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task CreateAsync_RejectsEnrollmentWhenCapacityIsFull()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var firstStudent = CreateStudent();
            var secondStudent = CreateStudent("Bob", "bob@test.com");
            var course = CreateCourse(capacity: 1);

            context.Students.AddRange(firstStudent, secondStudent);
            context.Courses.Add(course);
            await context.SaveChangesAsync();

            await AddEnrollmentAsync(context, firstStudent, course);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.CreateAsync(
                    secondStudent.StudentId, course.CourseId, CancellationToken.None));

            Assert.Equal(
                "This course has reached its enrollment capacity.",
                exception.Message);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task GetAllAsync_ReturnsAllEnrollments()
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

            await AddEnrollmentAsync(context, student1, course);
            await AddEnrollmentAsync(context, student2, course);

            var result = await service.GetAllAsync(
                new EnrollmentQuery(), CancellationToken.None);

            Assert.Equal(2, result.TotalRecords);
            Assert.Equal(2, result.Items.Count);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task GetMineAsync_ReturnsOnlySelectedStudentEnrollments()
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

            await AddEnrollmentAsync(context, student1, course);
            await AddEnrollmentAsync(context, student2, course);

            var result = await service.GetMineAsync(
                student1.StudentId, new EnrollmentQuery(), CancellationToken.None);

            Assert.Single(result.Items);
            Assert.Equal(student1.StudentId, result.Items[0].StudentId);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task GetForStudentAsync_ReturnsSelectedStudentEnrollments()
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

            await AddEnrollmentAsync(context, student1, course);
            await AddEnrollmentAsync(context, student2, course);

            var result = await service.GetForStudentAsync(
                student2.StudentId, new EnrollmentQuery(), CancellationToken.None);

            Assert.Single(result.Items);
            Assert.Equal(student2.StudentId, result.Items[0].StudentId);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task GetForCourseAsync_ReturnsSelectedCourseEnrollments()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var student = CreateStudent();
            var course1 = CreateCourse();
            var course2 = CreateCourse("Java Programming");

            context.Students.Add(student);
            context.Courses.AddRange(course1, course2);
            await context.SaveChangesAsync();

            await AddEnrollmentAsync(context, student, course1);
            await AddEnrollmentAsync(context, student, course2);

            var result = await service.GetForCourseAsync(
                course1.CourseId, new EnrollmentQuery(), CancellationToken.None);

            Assert.Single(result.Items);
            Assert.Equal(course1.CourseId, result.Items[0].CourseId);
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

            await AddEnrollmentAsync(context, student1, course);
            await AddEnrollmentAsync(context, student2, course);

            var result = await service.GetAllAsync(
                new EnrollmentQuery { Search = "Alice" },
                CancellationToken.None);

            Assert.Single(result.Items);
            Assert.Equal("Alice", result.Items[0].StudentName);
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
            var student1 = CreateStudent();
            var student2 = CreateStudent("Bob", "bob@test.com");
            var course = CreateCourse();

            context.Students.AddRange(student1, student2);
            context.Courses.Add(course);
            await context.SaveChangesAsync();

            await AddEnrollmentAsync(context, student1, course, EnrollmentStatus.Active);
            await AddEnrollmentAsync(context, student2, course, EnrollmentStatus.Cancelled);

            var result = await service.GetAllAsync(
                new EnrollmentQuery { Status = EnrollmentStatus.Cancelled },
                CancellationToken.None);

            Assert.Single(result.Items);
            Assert.Equal(EnrollmentStatus.Cancelled, result.Items[0].Status);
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
            var course1 = CreateCourse();
            var course2 = CreateCourse("Java Programming");

            context.Students.Add(student);
            context.Courses.AddRange(course1, course2);
            await context.SaveChangesAsync();

            await AddEnrollmentAsync(context, student, course1);
            await AddEnrollmentAsync(context, student, course2);

            var result = await service.GetAllAsync(
                new EnrollmentQuery { CourseId = course2.CourseId },
                CancellationToken.None);

            Assert.Single(result.Items);
            Assert.Equal(course2.CourseId, result.Items[0].CourseId);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task GetAllAsync_AppliesPagination()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var course = CreateCourse();
            var students = Enumerable.Range(1, 3)
                .Select(i => CreateStudent($"Student{i}", $"student{i}@test.com"))
                .ToList();

            context.Students.AddRange(students);
            context.Courses.Add(course);
            await context.SaveChangesAsync();

            foreach (var student in students)
                await AddEnrollmentAsync(context, student, course);

            var result = await service.GetAllAsync(
                new EnrollmentQuery { PageNumber = 2, PageSize = 2 },
                CancellationToken.None);

            Assert.Equal(3, result.TotalRecords);
            Assert.Equal(2, result.PageNumber);
            Assert.Equal(2, result.PageSize);
            Assert.Equal(2, result.TotalPages);
            Assert.Single(result.Items);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }
}
