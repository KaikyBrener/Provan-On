using System.Reflection;
using System.Text.Json;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace ApiProvaOnline.Infrastructure.OpenApi
{
    /// <summary>
    /// Marca como obrigatória no OpenAPI toda propriedade que não aceita nulo
    /// (tipo de valor sem "?" ou referência não anulável). Sem isso, o Swashbuckle
    /// deixa tudo opcional e os tipos gerados no frontend ficam com "campo?: tipo"
    /// mesmo quando a API sempre envia o campo.
    /// </summary>
    public class CamposObrigatoriosSchemaFilter : ISchemaFilter
    {
        private static readonly NullabilityInfoContext Nulabilidade = new();

        public void Apply(OpenApiSchema schema, SchemaFilterContext context)
        {
            if (schema.Properties == null || schema.Properties.Count == 0) return;

            foreach (var propriedade in context.Type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                var nomeJson = JsonNamingPolicy.CamelCase.ConvertName(propriedade.Name);
                if (!schema.Properties.ContainsKey(nomeJson)) continue;

                if (!AceitaNulo(propriedade))
                    schema.Required.Add(nomeJson);
            }
        }

        private static bool AceitaNulo(PropertyInfo propriedade)
        {
            var tipo = propriedade.PropertyType;
            if (tipo.IsValueType)
                return Nullable.GetUnderlyingType(tipo) != null;

            return Nulabilidade.Create(propriedade).ReadState != NullabilityState.NotNull;
        }
    }
}
