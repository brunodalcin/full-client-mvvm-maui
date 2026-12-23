namespace ClientHub.Contracts;

/// <summary>Values of the "code" member in problem responses, for the cases the app reacts to.</summary>
public static class ProblemCodes
{
    public const string EmailTaken = "email_taken";
    public const string StaleVersion = "stale_version";
}
