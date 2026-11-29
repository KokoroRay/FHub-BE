using FHub.Messaging;
using Npgsql;

namespace Content.Infrastructure.Messaging;

// Bộ xử lý các sự kiện tích hợp đến từ governance-service và taxonomy-service trong cùng transaction DB
public sealed class IntegrationEventHandler : IIntegrationEventHandler
{
    // Xử lý sự kiện kiểm duyệt từ governance-service và sự kiện gộp thẻ từ taxonomy-service
    public async Task HandleAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, IntegrationEvent message, CancellationToken ct)
    {
        // Nhánh 1: Xử lý yêu cầu kiểm duyệt (ẩn/hiện, khóa/mở bình luận, ghim/bỏ ghim nội dung) từ governance-service
        if (message.Source == "governance-service" && message.Kind == "content.moderation.requested")
        {
            var type = message.Data["target_type"]!.GetValue<string>().ToUpperInvariant();
            var id = message.Data["target_id"]!.GetValue<long>();
            var action = message.Data["action"]!.GetValue<string>().ToUpperInvariant();
            // Ánh xạ loại đối tượng sang tên bảng và cột khóa chính tương ứng
            var (table, key) = type switch
            {
                "QUESTION" or "DISCUSSION" => ("Questions", "QuestionId"), "ARTICLE" => ("Articles", "ArticleId"),
                "ANSWER" => ("Answers", "AnswerId"), "COMMENT" => ("Comments", "CommentId"),
                "WORKFLOW" => ("Workflows", "WorkflowId"), _ => throw new InvalidOperationException("Invalid moderation target")
            };
            var target = $"\"Content\".{Sql.Name(table)}";
            string update;
            // Xây dựng mệnh đề SET tùy theo hành động kiểm duyệt
            if (action is "HIDE_CONTENT" or "UNHIDE_CONTENT")
            {
                var hidden = action == "HIDE_CONTENT";
                update = $"\"DeletedAt\"={(hidden ? "CURRENT_TIMESTAMP" : "NULL")}";
                if (table is "Questions" or "Articles" or "Workflows")
                    update += $",\"Status\"='{(hidden ? "HIDDEN" : table == "Questions" ? "OPEN" : "PUBLISHED")}'";
            }
            else if (action is "LOCK_DISCUSSION" or "UNLOCK_DISCUSSION")
                update = $"\"AreCommentsLocked\"={(action == "LOCK_DISCUSSION" ? "true" : "false")}";
            else if (action is "PIN_CONTENT" or "UNPIN_CONTENT")
            {
                update = $"\"IsPinned\"={(action == "PIN_CONTENT" ? "true" : "false")}";
                if (message.Data["course_id"] is not null)
                {
                    var course = message.Data["course_id"]!.GetValue<long>();
                    if (course > 0) update += ",\"CourseId\"=" + course.ToString(System.Globalization.CultureInfo.InvariantCulture);
                }
            }
            else throw new InvalidOperationException("Invalid moderation action");
            // Cập nhật trực tiếp bản ghi và đẩy snapshot thay đổi vào hàng đợi Outbox
            await Sql.Execute(connection, transaction, $"UPDATE {target} SET {update},\"UpdatedAt\"=CURRENT_TIMESTAMP WHERE {Sql.Name(key)}=@p0", ct, id);
            await EventStore.Enqueue(connection, transaction, "Content", await EventStore.Snapshot(connection, transaction, "Content", table, key, id.ToString(), false, ct), ct);
        }
        // Nhánh 2: Xử lý sự kiện gộp thẻ ngữ nghĩa (tags.merged) từ taxonomy-service
        else if (message.Source == "taxonomy-service" && message.Kind == "tags.merged")
        {
            var sources = message.Data["source_ids"]!.AsArray().Select(n => n!.GetValue<long>()).ToArray();
            var destination = message.Data["destination_id"]!.GetValue<long>();
            var ids = new List<long>();
            // Thu thập danh sách ContentTagId bị ảnh hưởng để phát sự kiện đồng bộ sau khi gộp
            await using (var query = new NpgsqlCommand("SELECT \"ContentTagId\" FROM \"Content\".\"ContentTags\" WHERE \"SemanticTagId\"=ANY(@p)", connection, transaction))
            {
                query.Parameters.AddWithValue("p", sources);
                await using var reader = await query.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct)) ids.Add(reader.GetInt64(0));
            }
            // Loại bỏ bản ghi trùng lặp trước khi chuyển toàn bộ thẻ nguồn sang thẻ đích
            await Sql.Execute(connection, transaction, """
                WITH ranked AS (
                  SELECT "ContentTagId",row_number() OVER (PARTITION BY "QuestionId","ArticleId","WorkflowId","CourseReviewId","StudyMaterialId"
                    ORDER BY CASE WHEN "SemanticTagId"=@p1 THEN 0 ELSE 1 END,"ContentTagId") AS rn
                  FROM "Content"."ContentTags" WHERE "SemanticTagId"=ANY(@p0) OR "SemanticTagId"=@p1)
                DELETE FROM "Content"."ContentTags" t USING ranked r WHERE t."ContentTagId"=r."ContentTagId" AND r.rn>1;
                UPDATE "Content"."ContentTags" SET "SemanticTagId"=@p1 WHERE "SemanticTagId"=ANY(@p0);
                """, ct, sources, destination);
            // Đẩy snapshot các ContentTag đã cập nhật vào Outbox
            foreach (var id in ids)
                await EventStore.Enqueue(connection, transaction, "Content", await EventStore.Snapshot(connection, transaction, "Content", "ContentTags", "ContentTagId", id.ToString(), false, ct), ct);
        }
    }
}
