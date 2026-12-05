using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Entrelinhas.Api.Controllers;

// RF0055: a análise de vendas é só do perfil administrador.
// Sem login real no projeto, o perfil vem no cabeçalho X-Perfil, enviado pelo frontend quando a sessão é do admin.
// Não é segurança real: qualquer cliente HTTP pode enviar o cabeçalho (decisão declarada).
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class ExigePerfilAdminAttribute : ActionFilterAttribute
{
    public const string Cabecalho = "X-Perfil";

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var perfil = context.HttpContext.Request.Headers[Cabecalho].ToString();
        if (!string.Equals(perfil.Trim(), "admin", StringComparison.OrdinalIgnoreCase))
        {
            context.Result = new ContentResult
            {
                StatusCode = StatusCodes.Status403Forbidden,
                Content = "Acesso restrito ao administrador.",
                ContentType = "text/plain; charset=utf-8"
            };
        }
    }
}
