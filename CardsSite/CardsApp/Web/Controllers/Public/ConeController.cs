using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Results;

namespace HttpServer.Controllers;

/// <summary>Страница 2: карточка светового конуса. Адрес: /cone?id=1.</summary>
[Route("/cone")]
public class ConeController : AppController
{
    [Method("GET")]
    [Route("")]
    public Task<IHttpResult> ProcessDetails(string? id)
        => SafeAsync(async () =>
        {
            var model = await Services.Catalog.GetDetailsAsync(ParseId(id), Ct);
            if (model is null)
                return NotFoundPage("Световой конус не найден. Возможно, его удалили или адрес набран с ошибкой.");

            return View("Cone/Details.html", model, model.Name,
                raw: new Dictionary<string, string> { ["description"] = model.DescriptionHtml },
                scripts: ["/js/cone.js"], bodyClass: $"rarity-{model.Rarity}");
        });
}
