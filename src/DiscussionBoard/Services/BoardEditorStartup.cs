using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

[assembly: HostingStartup(typeof(DiscussionBoard.Services.BoardEditorStartup))]

namespace DiscussionBoard.Services;

// Register the page filter when ASP.NET Core discovers this application's hosting startup.
public sealed class BoardEditorStartup : IHostingStartup
{
    public void Configure(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
            services.Configure<MvcOptions>(options => options.Filters.Add(new BoardEditorFilter())));
    }
}
