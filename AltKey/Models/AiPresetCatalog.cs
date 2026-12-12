namespace AltKey.Models;

public sealed record AiPreset(string Id, string Label, string Prompt);

public static class AiPresetCatalog
{
    public const string CustomId = "custom";

    public const string LegacyTranslatePrompt =
        "너는 전문 번역가야. 문맥을 파악해서 영어 정서에 맞게 자연스럽게 의역해 줘.";

    public const string TranslatePrompt =
        "다음 한국어 텍스트를 문맥에 맞게 자연스러운 영어로 번역해 줘. 의미와 어조는 유지하고, 직역보다 자연스럽게 읽히는 표현을 써.";

    public static readonly AiPreset[] BuiltIns =
    [
        new("translate", "영번역", TranslatePrompt),
        new("proofread", "다듬기", "다음 텍스트의 맞춤법, 문법, 띄어쓰기를 바로잡아 줘. 의미는 유지하고 틀린 부분만 고쳐."),
        new("expand", "늘리기", "다음 짧은 메모를 완전한 문장과 자연스러운 단락으로 늘려 써 줘. 핵심 의미는 유지해."),
        new("tone_casual", "캐주얼", "다음 텍스트의 말투를 친근하고 캐주얼하게 바꿔 줘. 의미는 유지해."),
        new("tone_professional", "전문적", "다음 텍스트를 전문적이고 깔끔한 비즈니스 말투로 다듬어 줘. 의미는 유지해."),
        new("tone_formal", "공식적", "다음 텍스트를 공식하고 격식 있는 문체로 바꿔 줘. 의미는 유지해."),
    ];

    public static string ResolvePrompt(AppConfig config, string explicitPrompt)
    {
        if (!string.IsNullOrWhiteSpace(explicitPrompt))
            return explicitPrompt;

        if (!config.AiPresetUseEnabled)
            return config.AiDefaultPrompt;

        var builtIn = BuiltIns.FirstOrDefault(p => p.Id == config.AiPresetId);
        return builtIn?.Prompt ?? config.AiDefaultPrompt;
    }
}