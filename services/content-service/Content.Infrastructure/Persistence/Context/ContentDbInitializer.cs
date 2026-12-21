using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Content.Infrastructure.Persistence.Context;

// Khởi tạo và đảm bảo các bảng/cột bổ sung trong schema Content tồn tại khi khởi động dịch vụ.
public static class ContentDbInitializer
{
    // Thực thi script SQL tạo bảng ContentModerations, StudyMaterialFiles và cập nhật cột còn thiếu nếu chưa có
    public static async Task InitializeAsync(IServiceProvider serviceProvider, CancellationToken ct = default)
    {
        // Tạo scope DI để lấy DbContext và Logger
        using var scope = serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ContentDbContext>();
        var logger = scope.ServiceProvider.GetService<ILogger<ContentDbContext>>();

        try
        {
            const string sql = @"
                CREATE TABLE IF NOT EXISTS ""Content"".""ContentModerations"" (
                    ""ContentModerationId"" BIGSERIAL PRIMARY KEY,
                    ""TargetType"" VARCHAR(50) NOT NULL,
                    ""TargetId"" BIGINT NOT NULL,
                    ""AuthorUserId"" BIGINT NOT NULL,
                    ""TargetTitle"" VARCHAR(500) NOT NULL DEFAULT '',
                    ""TargetContentExcerpt"" TEXT,
                    ""Status"" VARCHAR(50) NOT NULL DEFAULT 'PENDING_REVIEW',
                    ""Severity"" VARCHAR(50) NOT NULL DEFAULT 'CLEAN',
                    ""Confidence"" DOUBLE PRECISION NOT NULL DEFAULT 0.0,
                    ""Categories"" VARCHAR(500),
                    ""ViolationReason"" VARCHAR(2000),
                    ""FastScanMatch"" VARCHAR(500),
                    ""RejectCount"" INT NOT NULL DEFAULT 0,
                    ""QuarantinedAt"" TIMESTAMP WITHOUT TIME ZONE,
                    ""CanAppealUntil"" TIMESTAMP WITHOUT TIME ZONE,
                    ""AppealReason"" VARCHAR(2000),
                    ""AppealedAt"" TIMESTAMP WITHOUT TIME ZONE,
                    ""ReviewedByStaffId"" BIGINT,
                    ""ReviewedAt"" TIMESTAMP WITHOUT TIME ZONE,
                    ""ReviewerNote"" VARCHAR(2000),
                    ""ReviewerDecision"" VARCHAR(50),
                    ""CreatedAt"" TIMESTAMP WITHOUT TIME ZONE DEFAULT CURRENT_TIMESTAMP,
                    ""UpdatedAt"" TIMESTAMP WITHOUT TIME ZONE DEFAULT CURRENT_TIMESTAMP
                );
                CREATE INDEX IF NOT EXISTS ""ix_contentmoderations_target"" ON ""Content"".""ContentModerations"" (""TargetType"", ""TargetId"");
                CREATE INDEX IF NOT EXISTS ""ix_contentmoderations_author"" ON ""Content"".""ContentModerations"" (""AuthorUserId"");
                CREATE INDEX IF NOT EXISTS ""ix_contentmoderations_status"" ON ""Content"".""ContentModerations"" (""Status"");

                DO $$
                BEGIN
                    IF EXISTS (
                        SELECT 1 FROM information_schema.columns
                        WHERE table_schema = 'Content' AND table_name = 'StudyMaterials' AND column_name = 'CourseId' AND is_nullable = 'NO'
                    ) THEN
                        ALTER TABLE ""Content"".""StudyMaterials"" ALTER COLUMN ""CourseId"" DROP NOT NULL;
                    END IF;
                END $$;

                CREATE TABLE IF NOT EXISTS ""Content"".""StudyMaterialFiles"" (
                    ""StudyMaterialFileId"" BIGSERIAL PRIMARY KEY,
                    ""StudyMaterialId"" BIGINT NOT NULL,
                    ""FileName"" VARCHAR(255) NOT NULL,
                    ""StorageObjectKey"" VARCHAR(1000) NOT NULL,
                    ""MimeType"" VARCHAR(100),
                    ""FileSizeBytes"" BIGINT NOT NULL,
                    ""DisplayOrder"" INT NOT NULL DEFAULT 0,
                    ""CreatedAt"" TIMESTAMP WITHOUT TIME ZONE DEFAULT CURRENT_TIMESTAMP,
                    CONSTRAINT ""fk_studymaterialfiles_studymaterials"" FOREIGN KEY (""StudyMaterialId"")
                        REFERENCES ""Content"".""StudyMaterials""(""StudyMaterialId"") ON DELETE CASCADE
                );
                CREATE INDEX IF NOT EXISTS ""ix_studymaterialfiles_studymaterialid"" ON ""Content"".""StudyMaterialFiles"" (""StudyMaterialId"");

                DO $$
                BEGIN
                    IF NOT EXISTS (
                        SELECT 1 FROM information_schema.columns
                        WHERE table_schema = 'Content' AND table_name = 'SeriesItems' AND column_name = 'QuestionId'
                    ) THEN
                        ALTER TABLE ""Content"".""SeriesItems"" ADD COLUMN ""QuestionId"" BIGINT NULL;
                    END IF;

                    IF NOT EXISTS (
                        SELECT 1 FROM information_schema.table_constraints
                        WHERE constraint_schema = 'Content' AND table_name = 'SeriesItems' AND constraint_name = 'fk_seriesitems_questions'
                    ) THEN
                        ALTER TABLE ""Content"".""SeriesItems""
                            ADD CONSTRAINT ""fk_seriesitems_questions""
                            FOREIGN KEY (""QuestionId"") REFERENCES ""Content"".""Questions""(""QuestionId"") ON DELETE CASCADE;
                    END IF;
                END $$;
            ";

            // Thực thi câu lệnh DDL idempotent để đồng bộ schema an toàn khi khởi động
            await db.Database.ExecuteSqlRawAsync(sql, ct);
            logger?.LogInformation("ContentModerations and StudyMaterialFiles tables verified/created successfully in schema Content.");
        }
        catch (Exception ex)
        {
            logger?.LogWarning(ex, "Could not initialize ContentModerations table on startup.");
        }
    }
}
