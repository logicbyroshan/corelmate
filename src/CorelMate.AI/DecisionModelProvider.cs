using System.Threading;
using System.Threading.Tasks;

namespace CorelMate.AI;

/// <summary>
/// Contract for lightweight /v1/systemone classification and template decision models
/// such as Kev-0.8B, H2O-Lightning-4B, Jev, Mammoth-1, and pplx-decider.
/// </summary>
public interface IDecisionModelProvider : IAiProvider
{
    Task<string> EvaluateSystemOneAsync(string systemOneRequestJson, CancellationToken cancellationToken);
}

public sealed class SystemOneProviderMetadata
{
    public string ModelId { get; set; } = "kev-0.8b";
    public string DisplayName { get; set; } = "Kev 0.8B (Apache 2.0 / SystemOne)";
    public string EndpointPath { get; set; } = "/v1/systemone";
}
