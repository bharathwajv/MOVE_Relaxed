namespace Niro.AI.Attributes;

/// <summary>Adds the property to the JSON schema's <c>required</c> list.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class RequiredAttribute : Attribute;

/// <summary>Leaves the property out of the JSON schema, so the model never sees it.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class IgnoreAttribute : Attribute;
