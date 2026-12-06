namespace StoreIt.Core.Localization;

public interface ILanguageService
{
    AppLanguage GetCurrentLanguage();
    void SetLanguage(AppLanguage language);
}
