using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Results;

namespace HttpServer.Controllers;

/// <summary>Страница 1: каталог световых конусов (поиск, фильтры, сортировка).</summary>
[Route("/")]
public class CatalogController : AppController
{
    [Method("GET")]
    [Route("")]
    public Task<IHttpResult> ProcessIndex(string? q, string? rarity, string? path, string? sort)
        => SafeAsync(async () =>
        {
            var model = await Services.Catalog.GetCatalogAsync(new CatalogQuery(q, rarity, path, sort), Ct);
            return View("Catalog/Index.html", model, "Световые конусы", scripts: ["/js/catalog.js"]);
        });
}
