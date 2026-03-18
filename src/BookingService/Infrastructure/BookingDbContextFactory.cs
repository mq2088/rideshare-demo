using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace BookingService.Infrastructure;

// Used only by EF CLI tools (dotnet ef migrations add).
// Not registered in DI — can be deleted after migrations are generated if preferred.
public class BookingDbContextFactory : IDesignTimeDbContextFactory<BookingDbContext>
{
    public BookingDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<BookingDbContext>()
            .UseNpgsql("Host=localhost;Database=rideshare;Username=postgres;Password=postgres")
            .Options;
        return new BookingDbContext(options);
    }
}
