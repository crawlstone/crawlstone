using System.Text.Json;
using Crawlstone.Engine.Infrastructure.Errors;
using FluentValidation;

namespace Crawlstone.Engine.Infrastructure.Validation;

public static class ValidatorExtensions
{
    extension<T>(IValidator<T> validator)
    {
        /// <summary>
        /// Throws an <c>invalid_request</c> that names every field with a problem, as the API writes it.
        /// </summary>
        public void ValidateOrRefuse(T request)
        {
            var result = validator.Validate(request);
            if (result.IsValid) return;

            var details = result.Errors
                .GroupBy(error => JsonNamingPolicy.CamelCase.ConvertName(error.PropertyName))
                .ToDictionary(field => field.Key, field => field.Select(error => error.ErrorMessage).ToArray());

            var refusal = new CrawlstoneError(ErrorCode.InvalidRequest, result.Errors[0].ErrorMessage)
            {
                Details = details
            };

            throw new CrawlstoneException(refusal);
        }
    }
}
