using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Salon.Infrastructure.Persistence;

namespace Salon.Api.Endpoints.CustomerApp;

internal static class CustomerSignupOtpOutboxProcessor
{
    private const string MessageType = "CUSTOMER_SIGNUP_OTP_REQUESTED";
    private static readonly HttpClient HttpClient = new();
    private static int _started;

    public static void Start(IServiceProvider services)
    {
        if (Interlocked.Exchange(ref _started, 1) != 0) return;

        var lifetime = services.GetRequiredService<IHostApplicationLifetime>();
        _ = Task.Run(() => RunAsync(services, lifetime.ApplicationStopping));
    }

    private static async Task RunAsync(IServiceProvider services, CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessBatchAsync(services, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch
            {
                // A failed batch must not terminate future outbox processing.
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
        }
    }

    private static async Task ProcessBatchAsync(IServiceProvider services, CancellationToken token)
    {
        await using var scope = services.CreateAsyncScope();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        if (!configuration.GetValue<bool>("Sms:Enabled")) return;

        var provider = configuration["Sms:Provider"]?.Trim();
        if (!string.Equals(provider, "Twilio", StringComparison.OrdinalIgnoreCase)) return;

        var dbContext = scope.ServiceProvider.GetRequiredService<SalonDbContext>();
        var now = DateTime.UtcNow;
        var messages = await dbContext.OutboxMessages
            .Where(item => item.MessageType == MessageType &&
                item.ProcessedAtUtc == null && item.AvailableAtUtc <= now)
            .OrderBy(item => item.OccurredAtUtc)
            .Take(20)
            .ToListAsync(token);

        foreach (var message in messages)
        {
            try
            {
                var payload = JsonSerializer.Deserialize<SignupOtpPayload>(
                    message.PayloadJson,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                    ?? throw new InvalidOperationException("OTP outbox payload is invalid.");

                var activeChallenge = await dbContext.CustomerSignupChallenges.AsNoTracking()
                    .AnyAsync(item => item.Id == payload.Id &&
                        item.SalonId == payload.SalonId &&
                        item.ConsumedAtUtc == null &&
                        item.RevokedAtUtc == null &&
                        item.ExpiresAtUtc > DateTime.UtcNow,
                        token);

                if (!activeChallenge)
                {
                    message.ProcessedAtUtc = DateTime.UtcNow;
                    message.LastError = "Discarded because the signup challenge is no longer active.";
                    await dbContext.SaveChangesAsync(token);
                    continue;
                }

                await SendTwilioSmsAsync(configuration, payload, token);
                message.ProcessedAtUtc = DateTime.UtcNow;
                message.LastError = null;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                message.RetryCount += 1;
                message.LastError = exception.Message.Length <= 1000
                    ? exception.Message
                    : exception.Message[..1000];
                var retrySeconds = Math.Min(900, 30 * (1 << Math.Min(message.RetryCount, 5)));
                message.AvailableAtUtc = DateTime.UtcNow.AddSeconds(retrySeconds);
            }

            await dbContext.SaveChangesAsync(token);
        }
    }

    private static async Task SendTwilioSmsAsync(
        IConfiguration configuration,
        SignupOtpPayload payload,
        CancellationToken token)
    {
        var accountSid = Required(configuration, "Sms:Twilio:AccountSid");
        var authToken = Required(configuration, "Sms:Twilio:AuthToken");
        var fromNumber = Required(configuration, "Sms:Twilio:FromNumber");

        var endpoint = $"https://api.twilio.com/2010-04-01/Accounts/{Uri.EscapeDataString(accountSid)}/Messages.json";
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue(
            "Basic",
            Convert.ToBase64String(Encoding.ASCII.GetBytes($"{accountSid}:{authToken}")));
        request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["To"] = payload.Destination,
            ["From"] = fromNumber,
            ["Body"] = $"Your salon verification code is {payload.Code}. It expires in 10 minutes."
        });

        using var response = await HttpClient.SendAsync(request, token);
        if (response.IsSuccessStatusCode) return;

        var body = await response.Content.ReadAsStringAsync(token);
        var detail = string.IsNullOrWhiteSpace(body) ? response.ReasonPhrase : body;
        throw new InvalidOperationException(
            $"Twilio SMS delivery failed ({(int)response.StatusCode}): {detail}");
    }

    private static string Required(IConfiguration configuration, string key)
    {
        var value = configuration[key]?.Trim();
        return string.IsNullOrWhiteSpace(value)
            ? throw new InvalidOperationException($"Required SMS setting '{key}' is not configured.")
            : value;
    }

    private sealed record SignupOtpPayload(
        long SalonId,
        long Id,
        string Destination,
        string Code,
        DateTime ExpiresAtUtc);
}
