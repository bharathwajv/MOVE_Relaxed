using System.ComponentModel;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Niro.AI.Attributes;
using Niro.AI.Tools;
using DataAnnotations = System.ComponentModel.DataAnnotations;

namespace Niro.AI.Tests.Tools;

public class ToolSchemaBuilderTests
{
    public enum Priority { Low, High }

    public sealed class LineItem
    {
        [Required] public string Sku { get; set; } = "";
        public decimal Price { get; set; }
        public Guid Id { get; set; }
    }

    public sealed class OrderDto
    {
        [Required, Description("Customer name")] public string Customer { get; set; } = "";
        public List<LineItem> Items { get; set; } = [];
        public Priority Priority { get; set; }
        public int? Quantity { get; set; }
        [Ignore] public string Secret { get; set; } = "";
        [JsonIgnore] public string Internal { get; set; } = "";
        [JsonPropertyName("order_ref")] public string? Reference { get; set; }
        public OrderDto? Parent { get; set; }
        [DataAnnotations.Required] public DateTime PlacedAt { get; set; }
    }

    public sealed class TreeNode
    {
        public string Name { get; set; } = "";
        public List<TreeNode> Children { get; set; } = [];
    }

    public sealed class Pair
    {
        public LineItem First { get; set; } = new();
        public LineItem Second { get; set; } = new();
    }

    private sealed class OrderTools : IToolProvider
    {
        public string Name => "schema-order-tools";

        [Tool("create_order", "Creates an order")]
        public ToolResponse CreateOrder(OrderDto order) => new(true, "");

        [Tool("get_time", "Returns the time")]
        public string GetTime(CancellationToken ct) => "now";

        public void NotATool(OrderDto order) { }

        public Task<List<Tool>> GetTools(CancellationToken ct = default) => Task.FromResult(this.CreateTools());
        public Task<ToolResponse> ExecuteToolAsync(ToolRequest toolRequest, CancellationToken ct = default) => this.InvokeToolAsync(toolRequest, ct);
    }

    private sealed class TwoParamTools : IToolProvider
    {
        public string Name => "schema-two-param";

        [Tool("bad", "Two params")]
        public string Bad(OrderDto a, LineItem b) => "";

        public Task<List<Tool>> GetTools(CancellationToken ct = default) => Task.FromResult(this.CreateTools());
        public Task<ToolResponse> ExecuteToolAsync(ToolRequest toolRequest, CancellationToken ct = default) => this.InvokeToolAsync(toolRequest, ct);
    }

    private sealed class StringParamTools : IToolProvider
    {
        public string Name => "schema-string-param";

        [Tool("bad", "String param")]
        public string Bad(string text) => text;

        public Task<List<Tool>> GetTools(CancellationToken ct = default) => Task.FromResult(this.CreateTools());
        public Task<ToolResponse> ExecuteToolAsync(ToolRequest toolRequest, CancellationToken ct = default) => this.InvokeToolAsync(toolRequest, ct);
    }

    [Fact]
    public void CreateParameter_Dto_MatchesSnapshot()
    {
        var actual = ToolSchemaJson.ToJsonNode(ToolSchemaBuilder.CreateParameter<OrderDto>());

        var expected = JsonNode.Parse("""
        {
          "type": "object",
          "required": ["customer", "placedAt"],
          "properties": {
            "customer": { "type": "string", "description": "Customer name" },
            "items": {
              "type": "array",
              "items": {
                "type": "object",
                "required": ["sku"],
                "properties": {
                  "sku": { "type": "string" },
                  "price": { "type": "number" },
                  "id": { "type": "string", "format": "uuid" }
                }
              }
            },
            "priority": { "type": "string", "enum": ["Low", "High"] },
            "quantity": { "type": "integer" },
            "order_ref": { "type": "string" },
            "parent": { "type": "object" },
            "placedAt": { "type": "string", "format": "date-time" }
          }
        }
        """);

        Assert.True(JsonNode.DeepEquals(expected, actual), $"Schema mismatch:\n{actual!.ToJsonString()}");
    }

    [Fact]
    public void CreateParameter_RequiredListPreservesDeclarationOrder()
    {
        var parameter = ToolSchemaBuilder.CreateParameter<OrderDto>();
        Assert.Equal(["customer", "placedAt"], parameter.Required);
    }

    [Fact]
    public void CreateParameter_IgnoredPropertiesAreOmitted()
    {
        var parameter = ToolSchemaBuilder.CreateParameter<OrderDto>();
        Assert.DoesNotContain("secret", parameter.Properties!.Keys);
        Assert.DoesNotContain("internal", parameter.Properties!.Keys);
        Assert.DoesNotContain("reference", parameter.Properties!.Keys);
        Assert.Contains("order_ref", parameter.Properties!.Keys);
    }

    [Fact]
    public void CreateParameter_SelfReferenceThroughList_StopsRecursion()
    {
        var parameter = ToolSchemaBuilder.CreateParameter<TreeNode>();

        var children = parameter.Properties!["children"];
        Assert.Equal("array", children.Type);
        Assert.Equal("object", children.Items!.Type);
        Assert.Null(children.Items.Properties);
    }

    [Fact]
    public void CreateParameter_SameTypeInSiblingProperties_IsExpandedEachTime()
    {
        var parameter = ToolSchemaBuilder.CreateParameter<Pair>();

        Assert.NotNull(parameter.Properties!["first"].Properties);
        Assert.NotNull(parameter.Properties!["second"].Properties);
        Assert.Equal(["sku"], parameter.Properties!["second"].Required);
    }

    [Fact]
    public void CreateTools_BuildsOneToolPerAttributedMethod()
    {
        var tools = new OrderTools().CreateTools();

        Assert.Equal(["create_order", "get_time"], tools.Select(t => t.Name).OrderBy(n => n));
        var create = tools.Single(t => t.Name == "create_order");
        Assert.Equal("Creates an order", create.Description);
        Assert.Contains("customer", create.Parameters.Properties!.Keys);
    }

    [Fact]
    public void CreateTools_ZeroParamTool_HasEmptyObjectSchema()
    {
        var tool = new OrderTools().CreateTools().Single(t => t.Name == "get_time");

        Assert.Equal("object", tool.Parameters.Type);
        Assert.NotNull(tool.Parameters.Properties);
        Assert.Empty(tool.Parameters.Properties);
        Assert.Null(tool.Parameters.Required);
        Assert.Equal("""{"type":"object","properties":{}}""", tool.ParametersToJson());
    }

    [Fact]
    public void CreateTools_MoreThanOneParameter_Throws()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => new TwoParamTools().CreateTools());
        Assert.Contains("zero or one parameter", ex.Message);
    }

    [Fact]
    public void CreateTools_NonPocoParameter_Throws()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => new StringParamTools().CreateTools());
        Assert.Contains("POCO", ex.Message);
    }
}
