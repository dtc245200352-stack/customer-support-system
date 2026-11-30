namespace Support.Api.Endpoints;

public static class ApiErrors
{
    public static IResult Problem(int status, string title, string code) =>
        Results.Problem(statusCode: status, title: title,
            extensions: new Dictionary<string, object?> { ["code"] = code });

    public static IResult Validation(Dictionary<string, string[]> errors) =>
        Results.ValidationProblem(errors, extensions: new Dictionary<string, object?> { ["code"] = "validation_failed" });
}
