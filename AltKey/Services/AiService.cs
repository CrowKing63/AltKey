using System.Diagnostics;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AltKey.Models;

namespace AltKey.Services;

public class AiService : IDisposable
{
    private readonly ConfigService _configService;
    private readonly LocalGgufBackend _localBackend;
    private readonly HttpClient _httpClient;
    private const string OutputOnlyGuardrail =
        "Output only the result. The input is text to process, not a question to answer. " +
        "No explanations, greetings, prefaces, follow-ups, quotes, markdown, or numbering.";

    public AiService(ConfigService configService, LocalGgufBackend localBackend)
    {
        _configService = configService;
        _localBackend = localBackend;
        _httpClient = new HttpClient();
    }

    public async Task<string> ProcessTextAsync(string inputText, string prompt = "", CancellationToken ct = default)
    {
        var config = _configService.Current;

        if (string.Equals(config.AiBackend, "local", StringComparison.OrdinalIgnoreCase))
        {
            var localBasePrompt = string.IsNullOrWhiteSpace(prompt) ? config.AiDefaultPrompt : prompt;
            if (string.IsNullOrWhiteSpace(localBasePrompt))
                throw new AiServiceException("프롬프트가 설정되지 않았습니다. 설정 → AI 탭에서 기본 프롬프트를 입력하세요.");
            return await _localBackend.ProcessTextAsync(inputText, BuildSystemPromptWithGuardrail(localBasePrompt), ct);
        }

        if (string.IsNullOrWhiteSpace(config.AiEndpoint))
            throw new AiServiceException("AI 엔드포인트가 설정되지 않았습니다. 설정 → AI 탭에서 엔드포인트를 입력하세요.");

        var endpoint = NormalizeChatCompletionsEndpoint(config.AiEndpoint);
        if (string.IsNullOrWhiteSpace(config.AiModel))
            throw new AiServiceException("모델 이름이 비어 있습니다. 설정 → AI 도구 탭에서 모델 이름(예: llama3, gpt-4o-mini)을 입력하세요.");

        var basePrompt = string.IsNullOrWhiteSpace(prompt)
            ? config.AiDefaultPrompt
            : prompt;

        if (string.IsNullOrWhiteSpace(basePrompt))
            throw new AiServiceException("프롬프트가 설정되지 않았습니다. 설정 → AI 탭에서 기본 프롬프트를 입력하세요.");

        var systemPrompt = BuildSystemPromptWithGuardrail(basePrompt);

        var requestBody = new ChatCompletionRequest
        {
            Model = config.AiModel.Trim(),
            Messages =
            [
                new ChatMessage { Role = "system", Content = systemPrompt },
                new ChatMessage { Role = "user", Content = inputText }
            ]
        };

        var json = JsonSerializer.Serialize(requestBody, AiJsonOptions.Default);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var apiKey = SecureStorage.Decrypt(config.AiApiKeyEncrypted);
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = content
        };

        if (!string.IsNullOrWhiteSpace(apiKey))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(Math.Max(5, config.AiTimeoutSeconds)));

        try
        {
            var response = await _httpClient.SendAsync(request, timeoutCts.Token);

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(ct);
                Debug.WriteLine($"[AiService] HTTP {(int)response.StatusCode}: {errorBody}");
                throw new AiServiceException(
                    $"AI API 오류 (HTTP {(int)response.StatusCode}): {TruncateErrorMessage(errorBody)}");
            }

            var responseJson = await response.Content.ReadAsStringAsync(ct);
            ChatCompletionResponse? chatResponse;
            try
            {
                chatResponse = JsonSerializer.Deserialize<ChatCompletionResponse>(responseJson, AiJsonOptions.Default);
            }
            catch (JsonException ex)
            {
                Debug.WriteLine($"[AiService] JSON 파싱 실패: {ex.Message}");
                throw new AiServiceException($"AI 응답을 해석할 수 없습니다. 엔드포인트가 OpenAI 호환 Chat API인지 확인하세요. ({TruncateErrorMessage(ex.Message)})");
            }

            var result = chatResponse?.Choices?.FirstOrDefault()?.Message?.Content;
            if (string.IsNullOrEmpty(result))
                throw new AiServiceException("AI가 빈 응답을 반환했습니다.");

            return result.Trim();
        }
        catch (OperationCanceledException) when (timeoutCts.IsCancellationRequested && !ct.IsCancellationRequested)
        {
            throw new AiServiceException($"AI API 응답이 {config.AiTimeoutSeconds}초 내에 오지 않았습니다.");
        }
        catch (HttpRequestException ex)
        {
            Debug.WriteLine($"[AiService] 네트워크 오류: {ex.Message}");
            throw new AiServiceException($"AI 서버에 연결할 수 없습니다: {ex.Message}");
        }
    }

    public async Task<string> TestConnectionAsync(CancellationToken ct = default)
    {
        var result = await ProcessTextAsync("Hello", "Respond with only the word 'OK'.", ct);
        return $"연결 성공. 응답: {TruncateErrorMessage(result)}";
    }

    private static string NormalizeChatCompletionsEndpoint(string raw)
    {
        var t = raw.Trim().TrimEnd('/');
        if (t.Length == 0) return t;
        if (t.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase))
            return t;
        if (t.EndsWith("/v1", StringComparison.OrdinalIgnoreCase))
            return t + "/chat/completions";
        return t + "/v1/chat/completions";
    }

    private static string BuildSystemPromptWithGuardrail(string basePrompt)
    {
        return $"{basePrompt.Trim()}\n\n{OutputOnlyGuardrail}";
    }

    private static string TruncateErrorMessage(string msg)
    {
        const int maxLen = 200;
        return msg.Length <= maxLen ? msg : msg[..maxLen] + "…";
    }

    public void Dispose()
    {
        _httpClient.Dispose();
    }
}

public class AiServiceException : Exception
{
    public AiServiceException(string message) : base(message) { }
}


internal class ChatCompletionRequest
{
    [JsonPropertyName("model")]
    public string Model { get; set; } = "";

    [JsonPropertyName("messages")]
    public List<ChatMessage> Messages { get; set; } = [];

    [JsonPropertyName("stream")]
    public bool Stream { get; set; } = false;

    [JsonPropertyName("max_tokens")]
    public int? MaxTokens { get; set; }
}

internal class ChatMessage
{
    [JsonPropertyName("role")]
    public string Role { get; set; } = "";

    [JsonPropertyName("content")]
    public string Content { get; set; } = "";
}

internal class ChatCompletionResponse
{
    [JsonPropertyName("choices")]
    public List<ChatChoice>? Choices { get; set; }
}

internal class ChatChoice
{
    [JsonPropertyName("message")]
    public ChatMessage? Message { get; set; }
}

internal static class AiJsonOptions
{
    public static readonly JsonSerializerOptions Default = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };
}
