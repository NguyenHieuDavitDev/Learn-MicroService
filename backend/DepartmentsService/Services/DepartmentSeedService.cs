using DepartmentsService.Dto;
using DepartmentsService.Repositories;

namespace DepartmentsService.Services;

public static class DepartmentSeedService
{
    public static async Task SeedDefaultDepartmentsAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IDepartmentRepository>();
        var app = scope.ServiceProvider.GetRequiredService<IDepartmentAppService>();

        if (await repository.CountAsync() > 0)
            return;

        var (hq, hqErr) = await app.CreateAsync(new CreateDepartmentDto(
            "HQ", "Ban Giám đốc", null, "024-1234-5678", "Tầng 5 — Tòa nhà trung tâm"));
        if (hq is null)
        {
            Console.WriteLine($"[DepartmentsService] Seed HQ thất bại: {hqErr}");
            return;
        }

        var (academic, _) = await app.CreateAsync(new CreateDepartmentDto(
            "ACADEMIC", "Phòng Đào tạo", hq.Id, null, "Tầng 3"));
        var (hr, _) = await app.CreateAsync(new CreateDepartmentDto(
            "HR", "Phòng Nhân sự", hq.Id, null, "Tầng 4"));
        var (sales, _) = await app.CreateAsync(new CreateDepartmentDto(
            "SALES", "Phòng Tuyển sinh", hq.Id, null, "Tầng 1"));

        if (academic is not null)
        {
            await app.CreateAsync(new CreateDepartmentDto(
                "ENGLISH", "Tổ Tiếng Anh", academic.Id, null, "Tầng 3 — Khu A"));
            await app.CreateAsync(new CreateDepartmentDto(
                "JLPT", "Tổ Tiếng Nhật", academic.Id, null, "Tầng 3 — Khu B"));
        }

        _ = hr;
        _ = sales;
        Console.WriteLine("[DepartmentsService] Đã seed sơ đồ phòng ban mẫu (cây tổ chức)");
    }
}
