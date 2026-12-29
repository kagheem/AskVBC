using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace AskVBC.Tests;

public static class TestData
{
    // The real cards from faq.json
    public static FaqService LoadFaq()
    {
        var faq = new FaqService();
        faq.Load();
        return faq;
    }

    public static FaqEntry Card(FaqService faq, string partOfQuestion)
    {
        return faq.Entries.Single(card => card.QuestionEn.Contains(partOfQuestion));
    }

    // A Kie.ai reply that picks a card, in the format the real service uses
    public static string KieReply(object cardId, string answer)
    {
        return JsonSerializer.Serialize(new
        {
            type = "message",
            content = new[]
            {
                new { type = "tool_use", name = "answer_student", input = new { card_id = cardId, answer } }
            }
        });
    }

    public static string OllamaReply(string answer)
    {
        return JsonSerializer.Serialize(new { message = new { content = answer } });
    }
}

// Pretends to be Kie.ai or Ollama, so the tests need no internet, no key and no credits
public sealed class FakeServer : IDisposable
{
    private readonly HttpListener _listener = new HttpListener();

    public string Url { get; }
    public int Status { get; set; } = 200;
    public string Reply { get; set; } = "";
    public TimeSpan Delay { get; set; } = TimeSpan.Zero;

    // What the app sent to us
    public ConcurrentQueue<string> Requests { get; } = new ConcurrentQueue<string>();
    public string? LastKey { get; private set; }

    public FakeServer()
    {
        Url = $"http://localhost:{FreePort()}/";
        _listener.Prefixes.Add(Url);
        _listener.Start();
        _ = Task.Run(ListenAsync);
    }

    // An address where nothing is running
    public static string DeadUrl()
    {
        return $"http://127.0.0.1:{FreePort()}/";
    }

    public string LastPrompt()
    {
        using JsonDocument doc = JsonDocument.Parse(Requests.Last());
        return doc.RootElement.GetProperty("messages")[0].GetProperty("content").GetString()!;
    }

    private async Task ListenAsync()
    {
        try
        {
            while (true)
            {
                HttpListenerContext context = await _listener.GetContextAsync();
                using var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
                Requests.Enqueue(await reader.ReadToEndAsync());
                LastKey = context.Request.Headers["Authorization"];

                await Task.Delay(Delay);
                context.Response.StatusCode = Status;
                await context.Response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes(Reply));
                context.Response.Close();
            }
        }
        catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException or InvalidOperationException)
        {
            // The test is over, or the app stopped waiting
        }
    }

    private static int FreePort()
    {
        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        int port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        return port;
    }

    public void Dispose()
    {
        _listener.Close();
    }
}
