namespace RoslynPad.UI;

public interface ITrustDocumentDialog : IDialog
{
    string? DocumentName { get; set; }
    bool IsTrusted { get; }
}
