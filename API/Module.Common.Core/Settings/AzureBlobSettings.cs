namespace Module.Common.Core.Settings;

public class AzureBlobSettings
{
    public string ContainerName { get; set; } = "uploads";
    public bool CreateContainerIfNotExists { get; set; } = true;
    public string ConnectionString { get; set; }
}