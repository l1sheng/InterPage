using System;

namespace InterPage.Library.Services;

public enum AlertKind
{
    Info,
    Success,
    Error
}

public record AlertMessage(string Text, AlertKind Kind);

/// <summary>
/// 轻量 UI 反馈服务：业务层只负责发消息，UI 层决定如何展示。
/// </summary>
public interface IAlertService
{
    event EventHandler<AlertMessage> AlertRaised;

    void Show(string message, AlertKind kind = AlertKind.Info);
}

public class AlertService : IAlertService
{
    public event EventHandler<AlertMessage> AlertRaised;

    public void Show(string message, AlertKind kind = AlertKind.Info)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        AlertRaised?.Invoke(this, new AlertMessage(message, kind));
    }
}
