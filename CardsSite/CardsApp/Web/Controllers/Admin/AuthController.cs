using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Results;

namespace HttpServer.Controllers;

/// <summary>Вход и выход из административной панели.</summary>
[Route("/admin")]
public class AuthController : AppController
{
    [Method("GET")]
    [Route("login")]
    public Task<IHttpResult> ProcessLoginForm(string? returnUrl)
        => SafeAsync(async () =>
        {
            if (await GetCurrentUserAsync() is not null)
                return Redirect(SafeReturnUrl(returnUrl));
            return LoginView(new LoginPageVm { ReturnUrl = SafeReturnUrl(returnUrl) });
        });

    [Method("POST")]
    [Route("login")]
    public Task<IHttpResult> ProcessLogin(string? login, string? password, string? returnUrl)
        => SafeAsync(async () =>
        {
            var errors = new ValidationErrors();
            var loginText = errors.Text("login", login, "Логин", 20, ValidationRules.Login(), minLength: 3,
                ruleMessage: "Логин: латинские буквы, цифры и _, от 3 до 20 символов.");
            if (string.IsNullOrEmpty(password))
                errors.Add("password", "Введите пароль.");

            UserEntity? user = null;
            if (errors.IsValid)
                user = await Services.Auth.SignInAsync(loginText, password, Ct);

            if (user is null)
            {
                return LoginView(new LoginPageVm
                {
                    Login = FieldVm.Of("login", "Логин", loginText, errors),
                    Password = FieldVm.Of("password", "Пароль", "", errors),
                    ReturnUrl = SafeReturnUrl(returnUrl),
                    Error = errors.IsValid ? "Неверный логин или пароль." : "",
                }, 400);
            }

            SetSessionCookie(SessionService.CreateSession(user.Id));
            return Redirect(SafeReturnUrl(returnUrl));
        });

    [Method("POST")]
    [Route("logout")]
    public Task<IHttpResult> ProcessLogout()
        => SafeAsync(() =>
        {
            SessionService.RemoveSession(SessionId);
            ClearSessionCookie();
            return Task.FromResult(Redirect("/admin/login"));
        });

    private IHttpResult LoginView(LoginPageVm model, int statusCode = 200)
        => View("Admin/Login.html", model, "Вход в админку", statusCode,
            scripts: ["/js/validation.js"], bodyClass: "admin admin-login", adminArea: true);

    /// <summary>Возвращать можно только на страницы админки этого же сайта (защита от открытого редиректа).</summary>
    private static string SafeReturnUrl(string? url)
        => url is not null && url.StartsWith("/admin", StringComparison.Ordinal) && !url.StartsWith("//") && !url.Contains('\\')
            && !url.StartsWith("/admin/login", StringComparison.OrdinalIgnoreCase)
            ? url : "/admin";
}
