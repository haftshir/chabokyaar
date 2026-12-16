using System.Windows;

namespace Chabokyaar.UI.Services;

internal static class PageViewTemplates
{
    public static void Register(ResourceDictionary resources, IPageRegistry registry)
    {
        foreach (var page in registry.Pages.DistinctBy(page => page.ViewModelType))
        {
            var template = new DataTemplate(page.ViewModelType)
            {
                VisualTree = new FrameworkElementFactory(page.ViewType)
            };
            resources.Add(template.DataTemplateKey, template);
        }
    }
}
