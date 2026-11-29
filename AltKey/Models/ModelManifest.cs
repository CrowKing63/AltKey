namespace AltKey.Models;

public class ModelManifest
{
    public List<ManifestEntry> Entries { get; set; } = [];

    public ManifestEntry? GetEntry(string component) =>
        Entries.FirstOrDefault(e => e.Component == component);

    public static ModelManifest Default => new()
    {
        Entries =
        {
            new ManifestEntry
            {
                Component = "engine",
                FileName = "llama-b12262-bin-win-cpu-x64.zip",
                SourceUrl = "https://github.com/ggml-org/llama.cpp/releases/download/b12262/llama-b12262-bin-win-cpu-x64.zip",
                Sha256 = "7d28975f1acc6c142954c4a0d1dfb9c3a3a13736c41f898890748cc067487d7a",
                SizeBytes = 25_044_988,
                Version = "b12262"
            },
            new ManifestEntry
            {
                Component = "model",
                FileName = "gemma-4-E2B_q4_0-it.gguf",
                SourceUrl = "https://huggingface.co/google/gemma-4-E2B-it-qat-q4_0-gguf/resolve/main/gemma-4-E2B_q4_0-it.gguf",
                Sha256 = "fa401b55b07ee70a54c6dae3903c783a6e65064312529ea57175cb5f8dec6634",
                SizeBytes = 3_349_516_256,
                Version = "q4_0"
            }
        }
    };
}

public class ManifestEntry
{
    public string Component { get; set; } = "";

    public string FileName { get; set; } = "";

    public string SourceUrl { get; set; } = "";

    public string Sha256 { get; set; } = "";

    public long SizeBytes { get; set; }

    public string Version { get; set; } = "";
}
