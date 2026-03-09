using System.Collections.Generic;
using Volo.Abp;

namespace AppTechCommerce.Products;

public record ProductValidationError(string Code, IReadOnlyDictionary<string, object>? Data = null)
{
    public BusinessException ToBusinessException()
    {
        var ex = new BusinessException(Code);
        if (Data is not null)
            foreach (var (key, value) in Data)
                ex.WithData(key, value);
        return ex;
    }
}
