using Microsoft.EntityFrameworkCore;
using Speakflow.Data;

namespace Speakflow.Api.Content;

public static class ContentCommand
{
    internal const string MissingConnection = "Cần cấu hình ConnectionStrings:Speakflow để nạp nội dung.";

    public static bool TryValidate(string[] args, TextWriter output, TextWriter error, out ValidatedContentSet? content,
        string? workingDirectory = null)
    {
        content = null;
        if (args.Length != 1 && (args.Length != 3 || args[1] != "--content-root"
            || string.IsNullOrWhiteSpace(args[2]) || args[2].StartsWith("--", StringComparison.Ordinal)))
        {
            error.WriteLine("Cách dùng: validate-content | seed-content [--content-root <thư-mục>].");
            return false;
        }

        string directory;
        try
        {
            directory = Path.GetFullPath(args.Length == 1 ? Path.Combine("content", "lessons") : args[2],
                workingDirectory ?? Environment.CurrentDirectory);
        }
        catch (Exception exception) when (exception is ArgumentException or IOException or NotSupportedException)
        {
            error.WriteLine("$: $: Đường dẫn thư mục nội dung không hợp lệ.");
            return false;
        }

        var result = LessonContentValidator.Validate(directory);
        if (!result.IsValid)
        {
            foreach (var diagnostic in result.Diagnostics)
                error.WriteLine(diagnostic);
            return false;
        }

        content = result.Content!;
        if (args[0] == "validate-content")
            output.WriteLine($"Processed {content.Lessons.Length} lesson files");
        return true;
    }

    public static async Task<int> SeedAsync(IServiceProvider services, ValidatedContentSet content,
        TextWriter output, TextWriter error, CancellationToken ct = default)
    {
        try
        {
            await using var scope = services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<SpeakflowDbContext>();
            if ((await db.Database.GetPendingMigrationsAsync(ct)).Any())
            {
                error.WriteLine("Cơ sở dữ liệu chưa được cập nhật. Hãy áp dụng các bản di trú trước khi nạp nội dung.");
                return 1;
            }

            var summary = await new ContentSeeder(services.GetRequiredService<IServiceScopeFactory>()).SeedAsync(content, ct);
            output.WriteLine($"Processed {summary.Processed} lesson files; Inserted {summary.Inserted}; Updated {summary.Updated}; Unchanged {summary.Unchanged}");
            return 0;
        }
        catch (ContentCommitUncertainException)
        {
            error.WriteLine("Chưa thể xác nhận kết quả nạp nội dung trong cơ sở dữ liệu.");
            return 1;
        }
        catch (Exception)
        {
            error.WriteLine("Không thể nạp nội dung. Hãy kiểm tra cấu hình, kết nối và lược đồ cơ sở dữ liệu.");
            return 1;
        }
    }
}
