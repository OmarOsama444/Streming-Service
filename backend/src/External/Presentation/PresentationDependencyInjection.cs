

using Microsoft.Extensions.DependencyInjection;

namespace Presentation;

public static class PresentationDependencyInjection
{
    public static IServiceCollection AddPresentation(this IServiceCollection services)
    {
        services.AddControllers()
            .AddApplicationPart(Presentation.AssemblyRefrence.Assembly);
        return services;
    }
}
