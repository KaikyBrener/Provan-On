using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;

namespace ApiProvaOnline.Infrastructure.Validation
{
    /// <summary>
    /// Roda o validador do FluentValidation de cada argumento da action antes dela.
    /// Substitui a validação automática do pacote FluentValidation.AspNetCore, que
    /// não é mais mantido. A resposta de erro é a mesma do [ApiController]
    /// (ValidationProblemDetails com status 400), montada pela mesma fábrica.
    /// Argumento sem validador registrado passa direto.
    /// </summary>
    public sealed class ValidacaoFilter : IAsyncActionFilter
    {
        private readonly IServiceProvider _services;
        private readonly ApiBehaviorOptions _comportamento;

        public ValidacaoFilter(IServiceProvider services, IOptions<ApiBehaviorOptions> comportamento)
        {
            _services = services;
            _comportamento = comportamento.Value;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            foreach (var argumento in context.ActionArguments.Values)
            {
                if (argumento is null) continue;

                var tipoValidador = typeof(IValidator<>).MakeGenericType(argumento.GetType());
                if (_services.GetService(tipoValidador) is not IValidator validador) continue;

                var resultado = await validador.ValidateAsync(
                    new ValidationContext<object>(argumento), context.HttpContext.RequestAborted);

                foreach (var erro in resultado.Errors)
                    context.ModelState.AddModelError(erro.PropertyName, erro.ErrorMessage);
            }

            if (!context.ModelState.IsValid)
            {
                context.Result = _comportamento.InvalidModelStateResponseFactory(context);
                return;
            }

            await next();
        }
    }
}
