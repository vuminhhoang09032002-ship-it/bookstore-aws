namespace BookInventory.Common;

using Amazon.Lambda.APIGatewayEvents;
using AWS.Lambda.Powertools.Tracing;
using System.Net;
using System.Text.Json;

public static class ApiGatewayResponseBuilder
{
    /// <summary>
    /// Origin allowed to call the API from a browser. Set ALLOWED_ORIGIN to restrict it (e.g. https://shop.example.com).
    /// </summary>
    private static string AllowedOrigin =>
        Environment.GetEnvironmentVariable("ALLOWED_ORIGIN") is { Length: > 0 } origin ? origin : "*";

    public static APIGatewayProxyResponse Build<T>(HttpStatusCode statusCode, T body) where T : class
    {
        return new APIGatewayProxyResponse()
        {
            StatusCode = (int)statusCode,
            Body = JsonSerializer.Serialize(new ApiWrapper<T>(body, statusCode.ToString()), typeof(ApiWrapper<T>)),
            Headers = BuildHeaders()
        };
    }

    public static APIGatewayProxyResponse Build(HttpStatusCode statusCode)
    {
        return new APIGatewayProxyResponse()
        {
            StatusCode = (int)statusCode,
            Headers = BuildHeaders()
        };
    }

    private static Dictionary<string, string> BuildHeaders()
    {
        return new Dictionary<string, string>
        {
            { "Content-Type", "application/json" },
            { "Access-Control-Allow-Origin", AllowedOrigin },
            { "traceparent", Tracing.GetEntity().TraceId }
        };
    }

    public static APIGatewayCustomAuthorizerResponse AuthorizedResponse(string principalId, string resource)
    {
        return new APIGatewayCustomAuthorizerResponse
        {
            PrincipalID = principalId,
            PolicyDocument = new APIGatewayCustomAuthorizerPolicy()
            {
                Version = "2012-10-17",
                Statement = new List<APIGatewayCustomAuthorizerPolicy.IAMPolicyStatement>()
                {
                    new()
                    {
                        Action = ["execute-api:Invoke"],
                        Effect = "Allow",
                        Resource = [resource]
                    }
                }
            }
        };
    }

    public static APIGatewayCustomAuthorizerResponse UnauthorizedResponse(string message)
    {
        return new APIGatewayCustomAuthorizerResponse
        {
            PrincipalID = $"unauthorized - {message}",
            PolicyDocument = new APIGatewayCustomAuthorizerPolicy()
            {
                Version = "2012-10-17",
                Statement = new List<APIGatewayCustomAuthorizerPolicy.IAMPolicyStatement>()
                {
                    new()
                    {
                        Action = ["*"],
                        Effect = "Deny",
                        Resource = ["*"]
                    }
                }
            }
        };
    }
}