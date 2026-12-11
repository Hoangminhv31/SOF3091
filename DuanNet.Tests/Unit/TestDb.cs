using DuanNet.Data;
using Microsoft.EntityFrameworkCore;

namespace DuanNet.Tests.Unit;

internal static class TestDb
{
    /// <summary>Tạo DbContext chạy trên bộ nhớ (mỗi test một database riêng, không cần SQL Server).</summary>
    public static StoreDbContext Create()
    {
        var options = new DbContextOptionsBuilder<StoreDbContext>()
            .UseInMemoryDatabase("duannet-tests-" + Guid.NewGuid())
            .Options;
        return new StoreDbContext(options);
    }
}
