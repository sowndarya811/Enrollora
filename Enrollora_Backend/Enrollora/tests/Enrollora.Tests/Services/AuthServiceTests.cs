
using Enrollora.Api.Data;
using Enrollora.Api.DTOs;
using Enrollora.Api.Models;
using Enrollora.Api.Repositories;
using Enrollora.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace Enrollora.Tests.Services;

public class AuthServiceTests
{
    private readonly Mock<IPasswordHasher> _hasher = new();
    private readonly Mock<ITokenService> _tokens = new();

    private async Task<(ApplicationDbContext Db, SqliteConnection Connection, AuthService Service)>
        CreateServiceAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;

        var db = new ApplicationDbContext(options);
        await db.Database.EnsureCreatedAsync();

        await db.Database.ExecuteSqlRawAsync(
            "PRAGMA ignore_check_constraints = ON;");

        var students = new Repository<Student>(db);
        var admins = new Repository<AdminUser>(db);

        var service = new AuthService(
            students,
            admins,
            _hasher.Object,
            _tokens.Object);

        return (db, connection, service);
    }

    private static RegisterStudentRequest RegistrationRequest() => new()
    {
        Name = " Test Student ",
        Email = " TEST@GMAIL.COM ",
        Password = "Password123",
        Department = " Computer Science ",
        Age = 21,
        CGPA = 8.5m
    };

    private static Student CreateStudent(
        string email = "student@gmail.com",
        StudentStatus status = StudentStatus.Approved)
    {
        return new Student
        {
            Name = "Test Student",
            Email = email,
            PasswordHash = "hashed-password",
            Department = "Computer Science",
            Age = 21,
            CGPA = 8.5m,
            Status = status
        };
    }

    private static AdminUser CreateAdmin(bool isActive = true)
    {
        return new AdminUser
        {
            Name = "Admin User",
            Email = "admin@gmail.com",
            PasswordHash = "hashed-password",
            IsActive = isActive
        };
    }

    private void SetupToken(string role, string name, string email)
    {
        _tokens.Setup(x => x.CreateToken(
                It.IsAny<string>(), name, email, role))
            .Returns(new LoginResponse(
                "test-token",
                role,
                name,
                email,
                DateTime.UtcNow.AddHours(2)));
    }

    [Fact]
    public async Task RegisterAsync_CreatesStudent_WhenEmailIsNew()
    {
        var (db, connection, service) = await CreateServiceAsync();

        try
        {
            _hasher.Setup(x => x.Hash("Password123"))
                .Returns("hashed-password");

            await service.RegisterAsync(
                RegistrationRequest(), CancellationToken.None);

            var student = await db.Students.SingleAsync();

            Assert.Equal("Test Student", student.Name);
            Assert.Equal("test@gmail.com", student.Email);
            Assert.Equal("Computer Science", student.Department);
            Assert.Equal("hashed-password", student.PasswordHash);
            Assert.Equal(StudentStatus.Pending, student.Status);
        }
        finally
        {
            await db.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task RegisterAsync_ThrowsException_WhenStudentEmailAlreadyExists()
    {
        var (db, connection, service) = await CreateServiceAsync();

        try
        {
            db.Students.Add(CreateStudent("test@gmail.com"));
            await db.SaveChangesAsync();

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.RegisterAsync(
                    RegistrationRequest(), CancellationToken.None));

            Assert.Equal(
                "An account with this email already exists.",
                exception.Message);
        }
        finally
        {
            await db.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task RegisterAsync_ThrowsException_WhenAdminEmailAlreadyExists()
    {
        var (db, connection, service) = await CreateServiceAsync();

        try
        {
            db.AdminUsers.Add(new AdminUser
            {
                Name = "Admin",
                Email = "test@gmail.com",
                PasswordHash = "hash"
            });

            await db.SaveChangesAsync();

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.RegisterAsync(
                    RegistrationRequest(), CancellationToken.None));

            Assert.Empty(await db.Students.ToListAsync());
        }
        finally
        {
            await db.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task LoginAsync_ReturnsAdminToken_WhenAdminCredentialsAreValid()
    {
        var (db, connection, service) = await CreateServiceAsync();

        try
        {
            db.AdminUsers.Add(CreateAdmin());
            await db.SaveChangesAsync();

            _hasher.Setup(x => x.Verify("hashed-password", "Password123"))
                .Returns(true);

            SetupToken("Administrator", "Admin User", "admin@gmail.com");

            var result = await service.LoginAsync(
                new LoginRequest
                {
                    Email = " ADMIN@GMAIL.COM ",
                    Password = "Password123"
                },
                CancellationToken.None);

            Assert.Equal("test-token", result.Token);
            Assert.Equal("Administrator", result.Role);
            Assert.Equal("Admin User", result.Name);
        }
        finally
        {
            await db.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task LoginAsync_ThrowsException_WhenAdminIsInactive()
    {
        var (db, connection, service) = await CreateServiceAsync();

        try
        {
            db.AdminUsers.Add(CreateAdmin(false));
            await db.SaveChangesAsync();

            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => service.LoginAsync(
                    new LoginRequest
                    {
                        Email = "admin@gmail.com",
                        Password = "Password123"
                    },
                    CancellationToken.None));
        }
        finally
        {
            await db.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task LoginAsync_ReturnsStudentToken_WhenStudentIsApproved()
    {
        var (db, connection, service) = await CreateServiceAsync();

        try
        {
            db.Students.Add(CreateStudent());
            await db.SaveChangesAsync();

            _hasher.Setup(x => x.Verify("hashed-password", "Password123"))
                .Returns(true);

            SetupToken("Student", "Test Student", "student@gmail.com");

            var result = await service.LoginAsync(
                new LoginRequest
                {
                    Email = "STUDENT@GMAIL.COM",
                    Password = "Password123"
                },
                CancellationToken.None);

            Assert.Equal("test-token", result.Token);
            Assert.Equal("Student", result.Role);
            Assert.Equal("Test Student", result.Name);
        }
        finally
        {
            await db.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task LoginAsync_ThrowsException_WhenStudentIsPending()
    {
        var (db, connection, service) = await CreateServiceAsync();

        try
        {
            db.Students.Add(CreateStudent(status: StudentStatus.Pending));
            await db.SaveChangesAsync();

            _hasher.Setup(x => x.Verify(It.IsAny<string>(), It.IsAny<string>()))
                .Returns(true);

            var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => service.LoginAsync(
                    new LoginRequest
                    {
                        Email = "student@gmail.com",
                        Password = "Password123"
                    },
                    CancellationToken.None));

            Assert.Equal(
                "Your account is pending administrator approval.",
                exception.Message);
        }
        finally
        {
            await db.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task LoginAsync_ThrowsException_WhenStudentIsRejected()
    {
        var (db, connection, service) = await CreateServiceAsync();

        try
        {
            db.Students.Add(CreateStudent(status: StudentStatus.Rejected));
            await db.SaveChangesAsync();

            _hasher.Setup(x => x.Verify(It.IsAny<string>(), It.IsAny<string>()))
                .Returns(true);

            var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => service.LoginAsync(
                    new LoginRequest
                    {
                        Email = "student@gmail.com",
                        Password = "Password123"
                    },
                    CancellationToken.None));

            Assert.Equal(
                "Your registration was rejected. Contact the administrator.",
                exception.Message);
        }
        finally
        {
            await db.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task LoginAsync_ThrowsException_WhenStudentDoesNotExist()
    {
        var (db, connection, service) = await CreateServiceAsync();

        try
        {
            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => service.LoginAsync(
                    new LoginRequest
                    {
                        Email = "unknown@gmail.com",
                        Password = "Password123"
                    },
                    CancellationToken.None));
        }
        finally
        {
            await db.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task LoginAsync_ThrowsException_WhenPasswordIsIncorrect()
    {
        var (db, connection, service) = await CreateServiceAsync();

        try
        {
            db.Students.Add(CreateStudent());
            await db.SaveChangesAsync();

            _hasher.Setup(x => x.Verify("hashed-password", "WrongPassword"))
                .Returns(false);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => service.LoginAsync(
                    new LoginRequest
                    {
                        Email = "student@gmail.com",
                        Password = "WrongPassword"
                    },
                    CancellationToken.None));
        }
        finally
        {
            await db.DisposeAsync();
            await connection.DisposeAsync();
        }
    }
}
