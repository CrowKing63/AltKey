using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace AltKey.Services;

public class LocalGgufBackend : IAsyncDisposable, IDisposable
{
    private readonly ISidecarProcess _sidecar;
    private readonly ModelStore _store;
    private readonly ConfigService _configService;
    private readonly TimeSpan? _idleTimeoutOverride;

    private readonly object _lock = new();
    private CancellationTokenSource? _idleCts;
    private int _activeRequests;
    private int _disposed;

    private const string ModelFileName = "gemma-4-E2B_q4_0-it.gguf";

    public bool IsLoaded => _sidecar.IsRunning;

    public event Action? Unloaded;

    public event Action? Loaded;

    public LocalGgufBackend(ISidecarProcess sidecar, ModelStore store, ConfigService configService)
        : this(sidecar, store, configService, null) { }

    internal LocalGgufBackend(ISidecarProcess sidecar, ModelStore store, ConfigService configService, TimeSpan? idleTimeoutOverride)
    {
        _sidecar = sidecar;
        _store = store;
        _configService = configService;
        _idleTimeoutOverride = idleTimeoutOverride;
    }

    public async Task<string> ProcessTextAsync(string inputText, string prompt, CancellationToken ct = default)
    {
        Interlocked.Increment(ref _activeRequests);
        try
        {
            for (var attempt = 0; ; attempt++)
            {
                try
                {
                    var wasRunning = _sidecar.IsRunning;
                    if (!wasRunning)
                        await _sidecar.StartAsync(_store.EnginePath, _store.ModelPath(ModelFileName), ct);

                    var result = await SendChatCompletionAsync(_sidecar.BaseUrl, inputText, prompt, ct);

                    if (!wasRunning)
                        Loaded?.Invoke();
                    return result;
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw;
                }
                catch when (attempt == 0 && _sidecar.IsRunning)
                {
                }
            }
        }
        finally
        {
            Interlocked.Decrement(ref _activeRequests);
            RestartIdleTimer();
        }
    }

    public async Task UnloadAsync()
    {
        CancelIdleTimer();
        if (!_sidecar.IsRunning)
            return;
        await _sidecar.DisposeAsync();
        Unloaded?.Invoke();
    }

    internal void RestartIdleTimer()
    {
        lock (_lock)
        {
            CancelIdleTimerLocked();
            var timeout = _idleTimeoutOverride
                ?? TimeSpan.FromMinutes(Math.Max(0, _configService.Current.AiLocalIdleUnloadMinutes));
            _idleCts = new CancellationTokenSource();
            var token = _idleCts.Token;
            _ = Task.Run(async () =>
            {
                try { await Task.Delay(timeout, token); }
                catch (OperationCanceledException) { return; }
                if (Volatile.Read(ref _activeRequests) > 0) return;
                await UnloadAsync();
            });
        }
    }

    internal void CancelIdleTimer()
    {
        lock (_lock)
        {
            CancelIdleTimerLocked();
        }
    }

    private void CancelIdleTimerLocked()
    {
        _idleCts?.Cancel();
        _idleCts?.Dispose();
        _idleCts = null;
    }

    internal static async Task<string> SendChatCompletionAsync(
        string baseUrl, string inputText, string systemPrompt, CancellationToken ct)
    {
        var requestBody = new ChatCompletionRequest
        {
            Model = "local",
            Messages =
            [
                new ChatMessage { Role = "system", Content = systemPrompt },
                new ChatMessage { Role = "user", Content = inputText }
            ],
            MaxTokens = 4096
        };

        using var httpClient = new HttpClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl.TrimEnd('/')}/v1/chat/completions")
        {
            Content = new StringContent(
                JsonSerializer.Serialize(requestBody, AiJsonOptions.Default), Encoding.UTF8, "application/json")
        };

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(60));

        try
        {
            var response = await httpClient.SendAsync(request, timeoutCts.Token);
            if (!response.IsSuccessStatusCode)
                throw new AiServiceException(await BuildLocalErrorAsync(response, ct));

            var json = await response.Content.ReadAsStringAsync(ct);
            var chatResponse = JsonSerializer.Deserialize<ChatCompletionResponse>(json, AiJsonOptions.Default);
            var result = chatResponse?.Choices?.FirstOrDefault()?.Message?.Content;
            if (string.IsNullOrEmpty(result))
                throw new AiServiceException("로컬 AI가 빈 응답을 반환했습니다.");
            return result.Trim();
        }
        catch (OperationCanceledException) when (timeoutCts.IsCancellationRequested && !ct.IsCancellationRequested)
        {
            throw new AiServiceException("로컬 AI 응답이 60초 내에 오지 않았습니다.");
        }
        catch (HttpRequestException ex)
        {
            throw new AiServiceException($"로컬 AI 서버에 연결할 수 없습니다: {ex.Message}");
        }
    }

    private static async Task<string> BuildLocalErrorAsync(HttpResponseMessage response, CancellationToken ct)
    {
        string? serverMsg = null;
        try
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(body);
            serverMsg = doc.RootElement.GetProperty("error").GetProperty("message").GetString();
        }
        catch {  }

        if (serverMsg is not null && serverMsg.Contains("exceeds the available context size"))
            return "선택한 텍스트가 너무 길어 처리할 수 없습니다. 더 짧은 단위로 나눠 다시 시도해 주세요.";
        return serverMsg is not null ? $"로컬 AI 오류: {serverMsg}" : $"로컬 AI 오류 (HTTP {(int)response.StatusCode})";
    }

    public ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return default;
        CancelIdleTimer();
        return _sidecar.DisposeAsync();
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;
        CancelIdleTimer();
        try
        {
            Task.Run(async () => await _sidecar.DisposeAsync()).Wait(TimeSpan.FromSeconds(10));
        }
        catch (TimeoutException)
        {
            App.LogError(new TimeoutException("사이드카 정리가 10초 안에 끝나지 않아 앱 종료 시 OS 정리로 넘겼습니다."));
        }
        catch (AggregateException ex)
        {
            App.LogError(ex);
        }
    }
}
