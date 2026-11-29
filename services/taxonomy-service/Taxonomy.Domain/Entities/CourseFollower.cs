namespace Taxonomy.Domain.Entities;

// Thực thể lưu trữ trạng thái theo dõi (follow/unfollow) môn học của người dùng
public class CourseFollower
{
    public long CourseFollowerId { get; set; }
    public long CourseId { get; set; }
    public long UserId { get; set; }
    public DateTime FollowedAt { get; set; } = DateTime.UtcNow;
    // Khác null nghĩa là người dùng đã hủy theo dõi (xóa mềm)
    public DateTime? UnfollowedAt { get; set; }

    // Thuộc tính tương thích ngược với tên gọi cũ CourseNodeFollowerId (không ánh xạ DB)
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public long CourseNodeFollowerId
    {
        get => CourseFollowerId;
        set => CourseFollowerId = value;
    }

    // Thuộc tính tương thích ngược với tên gọi cũ CourseNodeId (không ánh xạ DB)
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public long CourseNodeId
    {
        get => CourseId;
        set => CourseId = value;
    }

    public virtual Course Course { get; set; } = null!;

    // Bí danh tương thích ngược trỏ tới thực thể Course (không ánh xạ DB)
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public virtual Course CourseNode
    {
        get => Course;
        set => Course = value;
    }
}
