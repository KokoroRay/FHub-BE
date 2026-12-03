using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Content.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Content.Infrastructure.Moderation;

// Dịch vụ gửi thông báo kiểm duyệt sang communication-service qua HTTP (không chặn luồng chính nếu lỗi)
public sealed class NotificationDispatcher : INotificationDispatcher
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<NotificationDispatcher> _logger;
    private readonly string _communicationServiceUrl;

    public NotificationDispatcher(HttpClient httpClient, IConfiguration configuration, ILogger<NotificationDispatcher> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _httpClient.Timeout = TimeSpan.FromSeconds(5);

        var configured = Environment.GetEnvironmentVariable("COMMUNICATION_SERVICE_URL")
            ?? configuration["Services:Communication"]
            ?? "http://communication-service:8080";

        _communicationServiceUrl = configured.TrimEnd('/');
    }

    // Gửi thông báo tới một người dùng cụ thể qua endpoint nội bộ của communication-service
    public async Task SendNotificationAsync(
        long recipientUserId,
        string type,
        string title,
        string message,
        string? actionUrl = null,
        string? targetType = null,
        long? targetId = null,
        CancellationToken ct = default)
    {
        if (recipientUserId <= 0) return;

        try
        {
            var payload = new
            {
                recipient_user_id = recipientUserId,
                type = type,
                title = title,
                message = message,
                action_url = actionUrl ?? string.Empty,
                target_type = targetType ?? string.Empty,
                target_id = targetId ?? 0
            };

            var json = JsonSerializer.Serialize(payload);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            var endpoint = $"{_communicationServiceUrl}/api/communication/notifications";
            var response = await _httpClient.PostAsync(endpoint, content, ct);

            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(ct);
                _logger.LogWarning("Failed to dispatch notification to user {UserId}. Status: {StatusCode}, Body: {Body}",
                    recipientUserId, response.StatusCode, body);
            }
            else
            {
                _logger.LogInformation("Successfully dispatched notification '{Type}' to user {UserId}", type, recipientUserId);
            }
        }
        catch (Exception ex)
        {
            // Chỉ ghi cảnh báo để việc gửi thông báo không làm gián đoạn nghiệp vụ kiểm duyệt
            _logger.LogWarning(ex, "Could not send notification to user {UserId} via {Url}", recipientUserId, _communicationServiceUrl);
        }
    }

    // Đẩy sự kiện thời gian thực vào một WebSocket room (ví dụ: post:QUESTION:123)
    public async Task BroadcastRoomEventAsync(
        string room,
        string eventType,
        object payload,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(room) || string.IsNullOrWhiteSpace(eventType)) return;

        try
        {
            var bodyPayload = new
            {
                type = eventType,
                scope = "ROOM",
                room = room,
                payload = payload
            };

            var json = JsonSerializer.Serialize(bodyPayload);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");
            var endpoint = $"{_communicationServiceUrl}/api/communication/internal/events";
            var response = await _httpClient.PostAsync(endpoint, content, ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Failed to broadcast room event '{EventType}' to '{Room}'. Status: {StatusCode}",
                    eventType, room, response.StatusCode);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not broadcast room event '{EventType}' to '{Room}'", eventType, room);
        }
    }
}
