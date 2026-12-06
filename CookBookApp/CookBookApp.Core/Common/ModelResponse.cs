using CookBookApp.GCommon.Enums;

namespace CookBookApp.Core.Common;

public class ModelResponse 
{
    public ResponseStatus Status { get; set; }

    public string Message { get; set; } = string.Empty;
}

public class ModelResponse<T> : ModelResponse
{
    public T? Value { get; set; }
}
