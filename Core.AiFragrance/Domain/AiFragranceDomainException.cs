using Core.SharedKernel;

namespace Core.AiFragrance.Domain;

public sealed class AiFragranceDomainException : DomainException
{
    public AiFragranceDomainException(string code, string message) : base(code, message)
    {
    }
}
