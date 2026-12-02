using Intercon.Domain.ComplexTypes;
using Intercon.Domain.Entities;
using Intercon.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Intercon.Infrastructure.UnitTests;

internal sealed class SqliteTestDb : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public SqliteTestDb()
    {
        _connection.Open();
        Context = new InterconDbContext(
            new DbContextOptionsBuilder<InterconDbContext>().UseSqlite(_connection).Options);
        Context.Database.EnsureCreated();
    }

    public InterconDbContext Context { get; }

    public User AddUser(string name, bool isBanned = false)
    {
        var user = new User
        {
            FirstName = name,
            LastName = "Test",
            Email = $"{name}@mock.test",
            UserName = $"{name}@mock.test",
            IsBanned = isBanned
        };
        Context.Users.Add(user);
        Context.SaveChanges();

        return user;
    }

    public Business AddBusiness(User owner, string title)
    {
        var business = new Business
        {
            Title = title,
            ShortDescription = "Short",
            Address = new Address { Street = "1 Main St" },
            OwnerId = owner.Id
        };
        Context.Businesses.Add(business);
        Context.SaveChanges();

        return business;
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
