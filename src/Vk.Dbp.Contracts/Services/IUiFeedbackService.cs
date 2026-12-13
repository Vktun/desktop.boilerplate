namespace Vk.Dbp.Contracts.Services;

public enum UiFeedbackKind { Info, Success, Warning, Error }

/// <summary>Transient UI feedback; independent of the UI component library.</summary>
public interface IUiFeedbackService
{
    void Show(string message, UiFeedbackKind kind = UiFeedbackKind.Info);
}
