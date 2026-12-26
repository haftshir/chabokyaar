namespace Chabokyaar.Application.Modules.Commerce.Queries;

public sealed record SearchTransactionPeopleQuery(string SearchText, int Limit = 25);
