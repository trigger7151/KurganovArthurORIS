using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Results;

namespace HttpServer.Controllers;

/// <summary>Управление путями.</summary>
[Route("/admin/paths")]
public class AdminPathsController : AdminAreaController
{
    [Method("GET")]
    [Route("")]
    public Task<IHttpResult> ProcessIndex(string? msg)
        => AuthorizedAsync(async user =>
        {
            var rows = await Services.PathsAdmin.ListAsync(Ct);
            var (notice, isError) = msg switch
            {
                "created" => ("Путь добавлен.", false),
                "saved" => ("Изменения сохранены.", false),
                "deleted" => ("Путь удалён.", false),
                "inuse" => ("Нельзя удалить путь, к которому относятся световые конусы. Сначала перенесите их на другой путь.", true),
                _ => AdminController.Notice(msg),
            };
            var model = new AdminPathsPageVm
            {
                Items = rows.Select(r => new AdminPathRowVm
                {
                    Id = r.Path.Id, Name = r.Path.Name, Slug = r.Path.Slug,
                    ConesCount = r.ConesCount.ToString(), EditUrl = $"/admin/paths/edit?id={r.Path.Id}",
                }).ToList(),
                Notice = notice,
                NoticeIsError = isError,
            };
            return AdminView("Admin/Paths.html", model, "Пути", user, scripts: ["/js/admin.js"]);
        });

    [Method("GET")]
    [Route("edit")]
    public Task<IHttpResult> ProcessForm(string? id)
        => AuthorizedAsync(async user =>
        {
            var pathId = ParseId(id);
            var path = pathId == 0 ? new CombatPathEntity() : await Services.PathsAdmin.GetAsync(pathId, Ct);
            if (path is null)
                return MessagePage(404, "Путь не найден", "Возможно, его уже удалили.", user, adminArea: true);
            return FormView(user, new PathInput(path.Id, path.Name, path.Slug, path.Description), new ValidationErrors());
        });

    [Method("POST")]
    [Route("edit")]
    public Task<IHttpResult> ProcessSave(string? id, string? name, string? slug, string? description)
        => AuthorizedAsync(async user =>
        {
            var input = new PathInput(ParseId(id), name, slug, description);
            var result = await Services.PathsAdmin.SaveAsync(input, Ct);
            return result.Success
                ? Redirect($"/admin/paths?msg={(input.Id == 0 ? "created" : "saved")}")
                : FormView(user, input, result.Errors, 400);
        });

    [Method("POST")]
    [Route("delete")]
    public Task<IHttpResult> ProcessDelete(string? id)
        => AuthorizedAsync(async _ =>
        {
            var error = await Services.PathsAdmin.DeleteAsync(ParseId(id), Ct);
            return Redirect(error is null ? "/admin/paths?msg=deleted" : "/admin/paths?msg=inuse");
        });

    private IHttpResult FormView(UserEntity user, PathInput input, ValidationErrors errors, int statusCode = 200)
    {
        var model = new PathFormVm
        {
            Id = input.Id,
            Name = FieldVm.Of("name", "Название", input.Name, errors),
            Slug = FieldVm.Of("slug", "Ключ (латиница)", input.Slug, errors),
            Description = FieldVm.Of("description", "Описание", input.Description, errors),
            Error = errors.Get("form") is { Length: > 0 } e ? e : errors.IsValid ? "" : "Проверьте поля, отмеченные красным.",
        };
        return AdminView("Admin/PathEdit.html", model, model.PageTitle, user, statusCode,
            ["/js/validation.js", "/js/admin.js"]);
    }
}
