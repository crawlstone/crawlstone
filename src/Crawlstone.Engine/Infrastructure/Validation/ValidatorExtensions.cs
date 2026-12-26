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
        public void ValidateOrRefuse(T request) => validator.ValidateOrRefuse(new ValidationContext<T>(request));

        /// <summary>
        /// The same, for a validator that reads more than the request from its context.
        /// </summary>
        public void ValidateOrRefuse(ValidationContext<T> context)
        {
            var result = validator.Validate(context);
            if (result.IsValid) return;

            var details = result.Errors
                .GroupBy(error => ApiPath(error.PropertyName))
                .ToDictionary(field => field.Key, field => field.Select(error => error.ErrorMessage).ToArray());

            var refusal = new CrawlstoneError(ErrorCode.InvalidRequest, result.Errors[0].ErrorMessage)
            {
                Details = details
            };

            throw new CrawlstoneException(refusal);
        }
    }

    // Each step of a path such as Webhook.Url is a JSON name of its own
    private static string ApiPath(string propertyPath)
    {
        var names = propertyPath
            .Split('.')
            .Select(JsonNamingPolicy.CamelCase.ConvertName);

        return string.Join('.', names);
    }
}
