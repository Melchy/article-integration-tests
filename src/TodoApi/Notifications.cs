namespace TodoApi;

public interface INotificationSender
{
    Task Send(string text);
}

// Sends notifications to an external service, for example to a chat.
public sealed class HttpNotificationSender(HttpClient httpClient, IConfiguration configuration) : INotificationSender
{
    public async Task Send(string text)
    {
        var response = await httpClient.PostAsJsonAsync(configuration["Notifications:Url"], new { text });
        response.EnsureSuccessStatusCode();
    }
}
