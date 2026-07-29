using TypesService.Dto;
using TypesService.Repositories;

namespace TypesService.Services;

public static class TypeSeedService
{
    private static readonly (string Name, string Description)[] Defaults =
    [
        ("Loại hợp đồng", "Danh mục các loại hợp đồng dùng chung"),
        ("Loại bảo hiểm", "Danh mục các loại bảo hiểm"),
        ("Loại bằng cấp", "Danh mục bằng cấp / trình độ học vấn"),
        ("Loại chứng chỉ", "Danh mục chứng chỉ nghề nghiệp / ngoại ngữ"),
    ];

    public static async Task SeedDefaultTypesAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<ITypeRepository>();
        var app = scope.ServiceProvider.GetRequiredService<ITypeAppService>();

        var created = 0;
        foreach (var (name, description) in Defaults)
        {
            if (await repository.NameExistsAsync(name))
                continue;

            var (result, error) = await app.CreateAsync(new CreateTypeDto(name, description));
            if (result is not null) created++;
            else Console.WriteLine($"[TypesService] Seed '{name}' thất bại: {error}");
        }

        if (created > 0)
            Console.WriteLine($"[TypesService] Đã seed {created} loại dữ liệu mẫu");
    }
}
