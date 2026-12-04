namespace Atc.Rest.Api.Generator.Tests.Helpers;

public class HttpStatusCodeHelperTests
{
    // ========== Standard/Defined Status Codes ==========
    [Theory]
    [InlineData(200, "OK")]
    [InlineData(201, "Created")]
    [InlineData(202, "Accepted")]
    [InlineData(204, "NoContent")]
    [InlineData(301, "MovedPermanently")]
    [InlineData(302, "Found")]
    [InlineData(304, "NotModified")]
    [InlineData(400, "BadRequest")]
    [InlineData(401, "Unauthorized")]
    [InlineData(403, "Forbidden")]
    [InlineData(404, "NotFound")]
    [InlineData(405, "MethodNotAllowed")]
    [InlineData(409, "Conflict")]
    [InlineData(410, "Gone")]
    [InlineData(412, "PreconditionFailed")]
    [InlineData(413, "RequestEntityTooLarge")]
    [InlineData(415, "UnsupportedMediaType")]
    [InlineData(422, "UnprocessableEntity")]
    [InlineData(429, "TooManyRequests")]
    [InlineData(500, "InternalServerError")]
    [InlineData(501, "NotImplemented")]
    [InlineData(502, "BadGateway")]
    [InlineData(503, "ServiceUnavailable")]
    [InlineData(504, "GatewayTimeout")]
    public void ToEnumName_DefinedStatusCode_ReturnsEnumName(
        int statusCode,
        string expected)
    {
        // Act
        var result = HttpStatusCodeHelper.ToEnumName(statusCode);

        // Assert
        Assert.Equal(expected, result);
    }

    // ========== Non-Standard/Undefined Status Codes ==========
    [Theory]
    [InlineData(499, "Status499")]
    [InlineData(529, "Status529")]
    [InlineData(530, "Status530")]
    [InlineData(598, "Status598")]
    [InlineData(599, "Status599")]
    [InlineData(999, "Status999")]
    [InlineData(218, "Status218")]
    [InlineData(419, "Status419")]
    [InlineData(420, "Status420")]
    [InlineData(440, "Status440")]
    [InlineData(444, "Status444")]
    [InlineData(460, "Status460")]
    [InlineData(520, "Status520")]
    [InlineData(521, "Status521")]
    [InlineData(522, "Status522")]
    [InlineData(523, "Status523")]
    [InlineData(524, "Status524")]
    public void ToEnumName_UndefinedStatusCode_ReturnsStatusPrefix(
        int statusCode,
        string expected)
    {
        // Act
        var result = HttpStatusCodeHelper.ToEnumName(statusCode);

        // Assert
        Assert.Equal(expected, result);
    }

    // ========== Boundary Codes ==========
    [Theory]
    [InlineData(100, "Continue")]
    [InlineData(101, "SwitchingProtocols")]
    public void ToEnumName_InformationalCodes_ReturnsEnumName(
        int statusCode,
        string expected)
    {
        // Act
        var result = HttpStatusCodeHelper.ToEnumName(statusCode);

        // Assert
        Assert.Equal(expected, result);
    }

    // ========== StatusCodes Constant Lookup (shared by endpoint extractors) ==========
    [Theory]
    [InlineData("100", "Status100Continue")]
    [InlineData("200", "Status200OK")]
    [InlineData("404", "Status404NotFound")]
    [InlineData("429", "Status429TooManyRequests")]
    [InlineData("500", "Status500InternalServerError")]
    [InlineData("504", "Status504GatewayTimeout")]
    public void TryGetStatusCodesConstant_KnownCode_ReturnsConstantName(
        string statusCode,
        string expected)
    {
        // Act
        var found = HttpStatusCodeHelper.TryGetStatusCodesConstant(statusCode, out var constant);

        // Assert
        Assert.True(found);
        Assert.Equal(expected, constant);
    }

    [Theory]
    [InlineData("999")]
    [InlineData("418-invalid")]
    [InlineData("")]
    public void TryGetStatusCodesConstant_UnknownCode_ReturnsFalse(
        string statusCode)
    {
        // Act
        var found = HttpStatusCodeHelper.TryGetStatusCodesConstant(statusCode, out var constant);

        // Assert
        Assert.False(found);
        Assert.Null(constant);
    }

    // ========== Result Is Always a Valid C# Identifier ==========
    [Theory]
    [InlineData(200)]
    [InlineData(404)]
    [InlineData(499)]
    [InlineData(529)]
    [InlineData(999)]
    public void ToEnumName_AlwaysReturnsValidCSharpIdentifier(int statusCode)
    {
        // Act
        var result = HttpStatusCodeHelper.ToEnumName(statusCode);

        // Assert — must start with a letter and contain only letters/digits
        Assert.Matches(@"^[A-Za-z][A-Za-z0-9]*$", result);
    }

    // ========== IsRedirect (RFC 9110 §15.4 redirects that carry a Location) ==========
    [Theory]
    [InlineData(301, true)]
    [InlineData(302, true)]
    [InlineData(303, true)]
    [InlineData(307, true)]
    [InlineData(308, true)]
    [InlineData(300, false)] // Multiple Choices has no single Location
    [InlineData(304, false)] // Not Modified is no redirect
    [InlineData(200, false)]
    [InlineData(404, false)]
    public void IsRedirect_ReturnsExpectedResult(
        int statusCode,
        bool expected)
    {
        Assert.Equal(expected, HttpStatusCodeHelper.IsRedirect(statusCode));
    }

    // ========== ToHttpStatusCodeExpression (client-side System.Net.HttpStatusCode) ==========
    [Theory]
    [InlineData(200, "HttpStatusCode.OK")]
    [InlineData(404, "HttpStatusCode.NotFound")]
    [InlineData(500, "HttpStatusCode.InternalServerError")]
    [InlineData(418, "(HttpStatusCode)418")] // not a member of HttpStatusCode
    [InlineData(499, "(HttpStatusCode)499")]
    public void ToHttpStatusCodeExpression_ReturnsMemberOrCast(
        int statusCode,
        string expected)
    {
        Assert.Equal(expected, HttpStatusCodeHelper.ToHttpStatusCodeExpression(statusCode));
    }

    // ========== TryGetStatusCodesConstant against ASP.NET Core's own StatusCodes ==========
    [Fact]
    public void TryGetStatusCodesConstant_EveryCode_NamesAStatusCodesConstantOfThatValue_WhenOneExists()
    {
        var constants = typeof(Microsoft.AspNetCore.Http.StatusCodes)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral)
            .ToLookup(f => (int)f.GetRawConstantValue()!, f => f.Name);

        var wrong = new List<string>();

        for (var code = 100; code < 600; code++)
        {
            var known = HttpStatusCodeHelper.TryGetStatusCodesConstant(
                code.ToString(System.Globalization.CultureInfo.InvariantCulture),
                out var constant);
            var names = constants[code].ToList();
            if (known != names.Count > 0 || (known && !names.Contains(constant!, StringComparer.Ordinal)))
            {
                wrong.Add($"{code}: '{constant}', StatusCodes has [{string.Join(", ", names)}]");
            }
        }

        Assert.True(wrong.Count == 0, string.Join(Environment.NewLine, wrong));
    }
}