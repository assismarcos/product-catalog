namespace ProductCatalog.Domain;

// ADR-0005: an entity invariant broken by user input; services turn it into a validation error.
public sealed class DomainException(string message) : Exception(message);
