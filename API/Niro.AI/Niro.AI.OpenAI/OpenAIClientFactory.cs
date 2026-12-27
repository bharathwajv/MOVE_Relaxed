using System.ClientModel;
using OpenAI;

namespace Niro.AI.OpenAI;

/// <summary>Builds the <see cref="OpenAIClient"/> shared by all OpenAI services (registered keyed under <see cref="ProviderIds.OpenAI"/>).</summary>
public static class OpenAIClientFactory
{
    public static OpenAIClient Create(OpenAIProviderOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var clientOptions = new OpenAIClientOptions();
        if (!string.IsNullOrWhiteSpace(options.Endpoint)) clientOptions.Endpoint = new Uri(options.Endpoint);
        if (!string.IsNullOrWhiteSpace(options.Organization)) clientOptions.OrganizationId = options.Organization;
        if (!string.IsNullOrWhiteSpace(options.Project)) clientOptions.ProjectId = options.Project;

        return new OpenAIClient(new ApiKeyCredential(options.GetRequiredApiKey(ProviderIds.OpenAI)), clientOptions);
    }
}
