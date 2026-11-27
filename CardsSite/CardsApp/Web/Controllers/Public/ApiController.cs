using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Results;

namespace HttpServer.Controllers;

/// <summary>JSON-эндпоинты для AJAX-запросов.</summary>
[Route("/api")]
public class ApiController : AppController
{
    /// <summary>Каталог без перезагрузки страницы: те же фильтры, что и на главной.</summary>
    [Method("GET")]
    [Route("cones")]
    public Task<IHttpResult> ProcessCones(string? q, string? rarity, string? path, string? sort)
        => SafeAsync(async () =>
        {
            var page = await Services.Catalog.GetCatalogAsync(new CatalogQuery(q, rarity, path, sort), Ct);
            return JsonResponse(new
            {
                success = true,
                countText = page.CountText,
                countShort = page.CountShort,
                isFiltered = page.IsFiltered,
                items = page.Items,
            });
        }, json: true);

    /// <summary>Проверка уникальности названия конуса прямо при вводе в админке.</summary>
    [Method("GET")]
    [Route("cones/name-available")]
    public Task<IHttpResult> ProcessNameAvailable(string? name, string? id)
        => SafeAsync(async () =>
        {
            var text = (name ?? "").Trim();
            if (text.Length is < 2 or > 80)
                return JsonResponse(new { success = true, available = false });
            var available = await Services.ConesAdmin.IsNameAvailableAsync(text, ParseId(id), Ct);
            return JsonResponse(new { success = true, available });
        }, json: true);
}
