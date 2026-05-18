using NotificationApi.Providers;

namespace NotificationApi;

public class NotificationProcessor
{
    public void SendOne(Notification n)
    {
        n.Status = NotificationStatuses.Processing;
        n.Attempts += 1;
        n.LastAttemptAt = DateTime.Now.ToString("O");

        if (n.TargetChannels.Count == 0)
        {
            n.Status = NotificationStatuses.Failed;
            n.LastError = "No target channels";
            return;
        }

        var overallStatus = NotificationStatuses.Sent;
        var lastError = string.Empty;

        foreach (var target in n.TargetChannels)
        {
            var req = new Dictionary<string, string>
            {
                { "recipient", target.Value },
                { "message", n.Message }
            };

            ProviderResponse response;
            if (target.Type == "email")
            {
                response = EmailProvider.Send(req);
            }
            else if (target.Type == "sms")
            {
                response = SmsProvider.Send(req);
            }
            else if (target.Type == "push")
            {
                response = PushProvider.Send(req);
            }
            else
            {
                overallStatus = NotificationStatuses.Failed;
                lastError = "Unknown channel: " + target.Type;
                break;
            }

            lastError = response.Message;
            if (response.Result == "PermanentFailure")
            {
                overallStatus = NotificationStatuses.Failed;
                break;
            }

            if (response.Result == "TemporaryFailure")
            {
                if (overallStatus != NotificationStatuses.Failed)
                {
                    overallStatus = NotificationStatuses.RetryPending;
                }
            }
        }

        n.Status = overallStatus;
        n.LastError = lastError;
    }

    public void SendAll()
    {
        var pending = Storage.Notifications.Where(n => n.Status == NotificationStatuses.Pending || n.Status == NotificationStatuses.RetryPending).ToList();
        foreach (var n in pending)
        {
            SendOne(n);
        }
    }
}
