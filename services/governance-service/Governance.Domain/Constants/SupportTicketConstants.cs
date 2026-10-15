using System;
using System.Collections.Generic;

namespace Governance.Domain.Constants;

/// <summary>
/// Hằng số nghiệp vụ dùng chung cho Support Ticket (Status, Priority, Category, SenderType, giới hạn).
/// DB (DB-first) không có CHECK constraint cho các giá trị này nên mọi ràng buộc được tập trung tại đây.
/// </summary>
public static class SupportTicketConstants
{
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

        /// <summary>Các trạng thái được xem là ticket "đang mở" (chưa được giải quyết / đóng).</summary>
        public static readonly IReadOnlyCollection<string> Active = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            Open, InProgress, Waiting, OnHold
        };

        /// <summary>Các trạng thái mà Student được phép yêu cầu chuyển tới.</summary>
        public static readonly IReadOnlyCollection<string> StudentRequestable = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            Closed, Open
        };
    }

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

        /// <summary>Student chỉ được chọn LOW / NORMAL / HIGH. URGENT dành cho staff.</summary>
        public static readonly IReadOnlyCollection<string> StudentAllowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            Low, Normal, High
        };
    }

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

    public static class SenderTypes
    {
        public const string User = "USER";
        public const string Staff = "STAFF";
    }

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
