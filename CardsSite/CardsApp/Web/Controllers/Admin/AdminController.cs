using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Results;

namespace HttpServer.Controllers;

/// <summary>Страница 3: административная панель — управление световыми конусами.</summary>
[Route("/admin")]
public class AdminController : AdminAreaController
{
    private static readonly string[] FormScripts = ["/vendor/quill/quill.js", "/js/validation.js", "/js/admin.js"];

    [Method("GET")]
    [Route("")]
    public Task<IHttpResult> ProcessIndex(string? msg)
        => AuthorizedAsync(async user =>
        {
            var rows = await Services.ConesAdmin.ListAsync(Ct);
            var (notice, isError) = Notice(msg);
            var model = new AdminConesPageVm
            {
                Items = rows.Select(r => new AdminConeRowVm
                {
                    Id = r.Cone.Id,
                    Name = r.Cone.Name,
                    Rarity = r.Cone.Rarity,
                    Stars = CatalogService.Stars(r.Cone.Rarity),
                    PathName = r.PathName,
                    EditUrl = $"/admin/cone?id={r.Cone.Id}",
                    ViewUrl = $"/cone?id={r.Cone.Id}",
                }).ToList(),
                CountText = $"Всего: {rows.Count}",
                Notice = notice,
                NoticeIsError = isError,
            };
            return AdminView("Admin/Index.html", model, "Световые конусы", user, scripts: ["/js/admin.js"]);
        });

    [Method("GET")]
    [Route("cone")]
    public Task<IHttpResult> ProcessConeForm(string? id)
        => AuthorizedAsync(async user =>
        {
            var coneId = ParseId(id);
            ConeInput? input;
            if (coneId == 0)
            {
                input = new ConeInput(0, "", "", "", "", "", "", ["", "", ""], ["", "", ""], new string?[5]);
            }
            else
            {
                input = await Services.ConesAdmin.GetInputAsync(coneId, Ct);
                if (input is null)
                    return MessagePage(404, "Конус не найден", "Возможно, его уже удалили.", user, adminArea: true);
            }
            return await ConeFormView(user, input, new ValidationErrors());
        });

    [Method("POST")]
    [Route("cone")]
    public Task<IHttpResult> ProcessConeSave()
        => AuthorizedAsync(async user =>
        {
            var form = await ReadFormAsync();
            var input = new ConeInput(
                ParseId(form["id"]), form["name"], form["rarity"], form["pathId"], form["effectName"], form["imageUrl"],
                form["description"],
                LightConeAdminService.StatNames.Select(s => form[$"{s}{StatLevels.Min}"]).ToArray(),
                LightConeAdminService.StatNames.Select(s => form[$"{s}{StatLevels.Max}"]).ToArray(),
                Enumerable.Range(1, LightConeAdminService.EffectCount).Select(l => form[$"s{l}"]).ToArray());

            var result = await Services.ConesAdmin.SaveAsync(input, Ct);
            if (result.Success)
                return Redirect($"/admin?msg={(input.Id == 0 ? "created" : "saved")}");
            return await ConeFormView(user, input, result.Errors, 400);
        });

    [Method("POST")]
    [Route("cone/delete")]
    public Task<IHttpResult> ProcessConeDelete(string? id)
        => AuthorizedAsync(async _ =>
        {
            var deleted = await Services.ConesAdmin.DeleteAsync(ParseId(id), Ct);
            return Redirect(deleted ? "/admin?msg=deleted" : "/admin?msg=notfound");
        });

    /// <summary>
    /// Загрузка арта через AJAX: тело запроса — сам файл (Content-Type: image/png и т. п.).
    /// Атрибут [Authorize] фреймворка отвечает 401 в JSON, что и нужно для fetch-запроса.
    /// </summary>
    [Authorize]
    [Method("POST")]
    [Route("upload")]
    public Task<IHttpResult> ProcessUpload()
        => SafeAsync(async () =>
        {
            var (url, error) = await Services.Images.SaveAsync(
                Request.InputStream, Request.ContentType, Request.ContentLength64, Ct);
            return url is null
                ? JsonResponse(new { success = false, message = error }, 400)
                : JsonResponse(new { success = true, url });
        }, json: true);

    private async Task<IHttpResult> ConeFormView(UserEntity user, ConeInput input, ValidationErrors errors, int statusCode = 200)
    {
        var paths = await Services.PathsAdmin.GetAllAsync(Ct);
        FieldVm F(string name, string label, string? value) => FieldVm.Of(name, label, value, errors);
        var statLabels = new[] { "HP", "Атака", "Защита" };

        var model = new ConeFormVm
        {
            Id = input.Id,
            Name = F("name", "Название", input.Name),
            Rarity = F("rarity", "Редкость", input.Rarity),
            PathId = F("pathId", "Путь", input.PathId),
            EffectName = F("effectName", "Название эффекта", input.EffectName),
            ImageUrl = F("imageUrl", "Арт (902×1260)", input.ImageUrl),
            Description = F("description", "Описание", input.DescriptionHtml),
            Stats1 = LightConeAdminService.StatNames.Select((s, i) =>
                F($"{s}{StatLevels.Min}", statLabels[i], input.Stats1.ElementAtOrDefault(i))).ToList(),
            Stats80 = LightConeAdminService.StatNames.Select((s, i) =>
                F($"{s}{StatLevels.Max}", statLabels[i], input.Stats80.ElementAtOrDefault(i))).ToList(),
            Effects = Enumerable.Range(1, LightConeAdminService.EffectCount).Select(l =>
                F($"s{l}", $"S{l}", input.Effects.ElementAtOrDefault(l - 1))).ToList(),
            RarityOptions = new[] { "5", "4", "3" }.Select(r => new OptionVm
            {
                Value = r, Label = $"{r}★ — {CatalogService.Stars(int.Parse(r))}", IsSelected = r == input.Rarity,
            }).ToList(),
            PathOptions = paths.OrderBy(p => p.Id).Select(p => new OptionVm
            {
                Value = p.Id.ToString(), Label = p.Name, IsSelected = p.Id.ToString() == input.PathId,
            }).ToList(),
            Error = errors.Get("form") is { Length: > 0 } formError ? formError
                : errors.IsValid ? "" : "Проверьте поля, отмеченные красным.",
        };
        return AdminView("Admin/ConeEdit.html", model, model.PageTitle, user, statusCode, FormScripts);
    }

    internal static (string Text, bool IsError) Notice(string? code) => code switch
    {
        "created" => ("Световой конус добавлен.", false),
        "saved" => ("Изменения сохранены.", false),
        "deleted" => ("Световой конус удалён.", false),
        "notfound" => ("Запись не найдена: возможно, её уже удалили.", true),
        _ => ("", false),
    };
}
