using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace SkinPazar.Web.Services;

public sealed class DecimalInputBinderProvider : IModelBinderProvider
{
    private static readonly DecimalInputBinder Binder = new();

    public IModelBinder? GetBinder(ModelBinderProviderContext context) =>
        context.Metadata.UnderlyingOrModelType == typeof(decimal) ? Binder : null;
}

public sealed partial class DecimalInputBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext context)
    {
        var input = context.ValueProvider.GetValue(context.ModelName);
        if (input == ValueProviderResult.None)
            return Task.CompletedTask;

        context.ModelState.SetModelValue(context.ModelName, input);
        var value = input.FirstValue?.Trim() ?? "";
        if (value.Length == 0 && context.ModelMetadata.IsNullableValueType)
            context.Result = ModelBindingResult.Success(null);
        else if (DecimalPattern().IsMatch(value)
            && decimal.TryParse(value.Replace(',', '.'), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out var number))
            context.Result = ModelBindingResult.Success(number);
        else
            context.ModelState.TryAddModelError(context.ModelName, "Geçerli bir sayı girin. Örnek: 12,50");

        return Task.CompletedTask;
    }

    [GeneratedRegex(@"^[+-]?[0-9]+(?:[,.][0-9]+)?$")]
    private static partial Regex DecimalPattern();
}
