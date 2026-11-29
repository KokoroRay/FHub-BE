using System;
using System.Collections.Generic;

namespace Governance.Domain.Constants;

// Hằng số nghiệp vụ dùng chung cho Support Ticket (trạng thái, độ ưu tiên, danh mục, người gửi và giới hạn)
public static class SupportTicketConstants
{
    // Các trạng thái hợp lệ của phiếu hỗ trợ
    public static class Statuses
    {
        public const string Open = "OPEN";
        public const string InProgress = "IN_PROGRESS";
        public const string Waiting = "WAITING";
        public const string OnHold = "ON_HOLD";
        public const string Resolved = "RESOLVED";
        public const string Closed = "CLOSED";

        public static readonly IReadOnlyCollection<string> All = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            Open, InProgress, Waiting, OnHold, Resolved, Closed
        };

        // Các trạng thái được xem là ticket đang mở (chưa giải quyết hoặc đóng)
        public static readonly IReadOnlyCollection<string> Active = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            Open, InProgress, Waiting, OnHold
        };

        // Các trạng thái mà sinh viên được phép yêu cầu chuyển tới
        public static readonly IReadOnlyCollection<string> StudentRequestable = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            Closed, Open
        };
    }

    // Các mức độ ưu tiên của phiếu hỗ trợ
    public static class Priorities
    {
        public const string Low = "LOW";
        public const string Normal = "NORMAL";
        public const string Medium = "MEDIUM";
        public const string High = "HIGH";
        public const string Urgent = "URGENT";

        public static readonly IReadOnlyCollection<string> All = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            Low, Normal, Medium, High, Urgent
        };

        // Sinh viên chỉ được chọn LOW / NORMAL / HIGH; URGENT dành riêng cho nhân viên hỗ trợ
        public static readonly IReadOnlyCollection<string> StudentAllowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            Low, Normal, High
        };
    }

    // Các danh mục phân loại phiếu hỗ trợ
    public static class Categories
    {
        public const string Account = "ACCOUNT";
        public const string Academic = "ACADEMIC";
        public const string Content = "CONTENT";
        public const string Technical = "TECHNICAL";
        public const string Verification = "VERIFICATION";
        public const string Report = "REPORT";
        public const string Feedback = "FEEDBACK";
        public const string Other = "OTHER";

        public static readonly IReadOnlyCollection<string> All = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            Account, Academic, Content, Technical, Verification, Report, Feedback, Other
        };
    }

    // Phân loại người gửi tin nhắn trong phiếu hỗ trợ (người dùng hoặc nhân viên)
    public static class SenderTypes
    {
        public const string User = "USER";
        public const string Staff = "STAFF";
    }

    // Các giới hạn độ dài trường dữ liệu và chống spam cho phiếu hỗ trợ
    public static class Limits
    {
        public const int SubjectMinLength = 5;
        public const int SubjectMaxLength = 300;          // VARCHAR(300)
        public const int CategoryMaxLength = 50;          // VARCHAR(50)
        public const int PriorityMaxLength = 20;          // VARCHAR(20)
        public const int StatusMaxLength = 30;            // VARCHAR(30)
        public const int TicketNumberMaxLength = 30;      // VARCHAR(30)
        public const int DescriptionMinLength = 20;
        public const int DescriptionMaxLength = 5000;     // TEXT – giới hạn nghiệp vụ
        public const int ReplyBodyMinLength = 2;
        public const int ReplyBodyMaxLength = 4000;       // TEXT – giới hạn nghiệp vụ
        public const int AttachmentUrlMaxLength = 1000;   // VARCHAR(1000)
        public const int SearchTermMaxLength = 100;
        public const int MaxPageSize = 100;

        public const int MaxActiveTicketsPerStudent = 5;
        public const int TicketNumberGenerationAttempts = 5;

        public static readonly TimeSpan CreateTicketCooldown = TimeSpan.FromSeconds(60);
        public static readonly TimeSpan DuplicateReplyWindow = TimeSpan.FromMinutes(1);
        public static readonly TimeSpan ReopenWindow = TimeSpan.FromDays(7);
    }
}
