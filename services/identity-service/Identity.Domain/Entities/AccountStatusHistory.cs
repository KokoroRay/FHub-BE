using System;

namespace Identity.Domain.Entities;

// Entity lưu lịch sử thay đổi trạng thái tài khoản phục vụ kiểm toán (audit)
public class AccountStatusHistory
{
    public long StatusHistoryId { get; set; }
    public long? UserId { get; set; }
    public long? StaffId { get; set; }
    public string? OldStatus { get; set; }
    public string NewStatus { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public string ChangeSource { get; set; } = string.Empty;
    public long? SourceActorId { get; set; }
    public string? SourceActorType { get; set; }
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;

    // Thuộc tính alias không ánh xạ DB, giữ tương thích ngược với mã nguồn cũ
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public long? SourceActionId
    {
        get => SourceActorId;
        set => SourceActorId = value;
    }

    public virtual User? User { get; set; }
    public virtual Staff? Staff { get; set; }
}
