namespace AskVBC.Tests;

public sealed class AppSettingsTests : IDisposable
{
    private readonly string _path = Path.GetTempFileName();

    private AppSettings Load(string json)
    {
        File.WriteAllText(_path, json);
        return AppSettings.Load(_path);
    }

    [Fact]
    public void TheRealSettingsFileCanBeRead()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        AppSettings settings = AppSettings.Load(path);

        Assert.NotEqual(AiMode.Off, settings.AiMode);        // Off would mean that the file is broken
        Assert.StartsWith("https://", settings.Kie.Url);     // the key must never travel unencrypted
        Assert.True(settings.Kie.TimeoutSeconds > 0);
        Assert.True(settings.Ollama.TimeoutSeconds > 0);
    }

    [Fact]
    public void MissingLinesKeepTheirDefault()
    {
        AppSettings settings = Load("{ \"AiMode\": \"Ollama\", \"Kie\": { \"TimeoutSeconds\": 3 } }");

        Assert.Equal(AiMode.Ollama, settings.AiMode);
        Assert.Equal(3, settings.Kie.TimeoutSeconds);
        Assert.Equal("claude-haiku-5-5", settings.Kie.Model);
        Assert.Equal(3, settings.RememberQuestions);
    }

    [Theory]
    [InlineData("{ \"AiMode\": \"Bth\" }")]
    [InlineData("not json")]
    [InlineData("")]
    public void ABrokenFileTurnsTheAiOff(string json)
    {
        Assert.Equal(AiMode.Off, Load(json).AiMode);
    }

    [Fact]
    public void AMissingFileTurnsTheAiOff()
    {
        Assert.Equal(AiMode.Off, AppSettings.Load(_path + ".missing").AiMode);
    }

    public void Dispose()
    {
        File.Delete(_path);
    }
}
