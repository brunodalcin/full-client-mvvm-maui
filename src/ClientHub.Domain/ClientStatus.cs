namespace ClientHub.Domain;

public enum ClientStatus
{
    /// <summary>Has not bought yet. Every client starts here and never returns.</summary>
    Lead,
    Active,
    /// <summary>No longer served. Can be reactivated.</summary>
    Inactive,
}
