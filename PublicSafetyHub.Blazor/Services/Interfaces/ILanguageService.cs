namespace PublicSafetyHub.Blazor.Services.Interfaces;

public interface ILanguageService
{
    string Language { get; }

    event Action LanguageChanged;

    Task InitializeAsync();

    Task ChangeLanguageAsync(string language);
}
