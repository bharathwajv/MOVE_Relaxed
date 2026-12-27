using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Niro.AI.Tools;

namespace Module.AI.Infrastructure.Tools;

/// <summary>Two tools the example agent can call. Mention a tool name in the prompt to select it when using the dummy provider.</summary>
public sealed class DemoTools : IToolProvider
{
    public string Name => "demo-tools";

    [Tool("Echo", "Returns the message unchanged.")]
    public string Echo(EchoRequest request) => request.Message;

    [Tool("GetTime", "Returns the current UTC time.")]
    public string GetTime() => DateTimeOffset.UtcNow.ToString("O");

    public Task<List<Tool>> GetTools(CancellationToken ct = default) => Task.FromResult(this.CreateTools());

    public Task<ToolResponse> ExecuteToolAsync(ToolRequest toolRequest, CancellationToken ct = default) =>
        this.InvokeToolAsync(toolRequest, ct);
}

public sealed class EchoRequest
{
    [Required]
    [Description("Text to echo.")]
    public string Message { get; set; } = "";
}
