namespace ProductCatalog.Domain;

// The Domain cannot return the Application Error, so the tree answers with this and the service maps it.
public enum TreeCheck
{
    Ok,
    Cycle,
    MaxDepthExceeded,
}
