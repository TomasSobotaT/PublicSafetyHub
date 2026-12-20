using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace PublicSafetyHub.Blazor.Components.Common;

public abstract class LocalizedComponent<TResource> : ComponentBase
{
    [Inject]
    protected IStringLocalizer<TResource> Localizer { get; set; }

    [CascadingParameter(Name = "UiLanguage")]
    protected string UiLanguage { get; set; }
}
