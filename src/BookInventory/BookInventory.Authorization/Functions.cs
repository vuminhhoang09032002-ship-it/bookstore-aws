using System.Text.Json;
using System.Text.Json.Serialization;
using Amazon.Lambda.Core;
using Amazon.Lambda.Annotations;
using Amazon.Lambda.APIGatewayEvents;
using AWS.Lambda.Powertools.Logging;
using AWS.Lambda.Powertools.Metrics;
using AWS.Lambda.Powertools.Tracing;
using BookInventory.Authorization.Utility;
using BookInventory.Common;

[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace BookInventory.Authorization;

/// <summary>
/// Lambda authorizer: validates the Cognito access token and checks the user's Cognito groups
/// against the role permissions configured in CDK (ROLE_PERMISSIONS).
/// </summary>
[JsonSerializable(typeof(APIGatewayCustomAuthorizerRequest))]
[JsonSerializable(typeof(APIGatewayCustomAuthorizerResponse))]
public class Functions
{
    private const string COGNITO_USER_POOL_ID = "COGNITO_USER_POOL_ID";
    private const string COGNITO_USER_POOL_CLIENT_ID = "COGNITO_USER_POOL_CLIENT_ID";
    private const string AWS_REGION = "AWS_REGION";
    private const string ROLE_PERMISSIONS = "ROLE_PERMISSIONS";
    private const string GROUPS_CLAIM = "cognito:groups";
    private readonly ICognitoJwtVerifier jwtVerifier;
    private readonly Dictionary<string, List<string>> rolePermissions;

    /// <summary>
    /// Default constructor.
    /// </summary>
    /// <remarks>
    /// The implementation that we
    /// instantiated in <see cref="Startup"/> will be injected here.
    /// </remarks>
    public Functions(ICognitoJwtVerifier jwtVerifier)
    {
        this.jwtVerifier = jwtVerifier;
        // Map of "<method> <resourcePath>" (lower-case method) to the Cognito groups allowed to call it
        var json = Environment.GetEnvironmentVariable(ROLE_PERMISSIONS);
        rolePermissions = string.IsNullOrWhiteSpace(json)
            ? new Dictionary<string, List<string>>()
            : JsonSerializer.Deserialize<Dictionary<string, List<string>>>(json) ?? new Dictionary<string, List<string>>();
    }

    [LambdaFunction()]
    [Logging(LogEvent = true, CorrelationIdPath = CorrelationIdPaths.ApiGatewayRest)]
    [Metrics(CaptureColdStart = true)]
    [Tracing(CaptureMode = TracingCaptureMode.ResponseAndError)]
    public async Task<APIGatewayCustomAuthorizerResponse> BookInventoryAuthorizer(APIGatewayCustomAuthorizerRequest request)
    {
        // Header lookup is case-insensitive and must not throw when the header is missing
        var authorizationHeader = request.Headers?
            .FirstOrDefault(h => string.Equals(h.Key, "Authorization", StringComparison.OrdinalIgnoreCase))
            .Value;
        if (string.IsNullOrWhiteSpace(authorizationHeader))
        {
            Logger.LogWarning("Authorization header is missing");
            return ApiGatewayResponseBuilder.UnauthorizedResponse("Missing Authorization header");
        }

        string token = StripBearerPrefix(authorizationHeader);
        try
        {
            // Validate signature, issuer, client id and expiry against the Cognito user pool
            var principal = await jwtVerifier.ValidateTokenAsync(
                token,
                Environment.GetEnvironmentVariable(COGNITO_USER_POOL_ID)!,
                Environment.GetEnvironmentVariable(COGNITO_USER_POOL_CLIENT_ID)!,
                Environment.GetEnvironmentVariable(AWS_REGION)!);

            var userName = jwtVerifier.GetUsernameFromToken(token);
            var groups = principal.Claims.Where(c => c.Type == GROUPS_CLAIM).Select(c => c.Value).ToList();
            var actionId = $"{request.RequestContext.HttpMethod.ToLower()} {request.RequestContext.ResourcePath}";

            var allowed = IsAllowed(rolePermissions, actionId, groups);
            Logger.LogInformation($"Authorization decision for user {userName}: {(allowed ? "ALLOW" : "DENY")} for action {actionId}, groups: {string.Join(",", groups)}");

            return allowed
                ? ApiGatewayResponseBuilder.AuthorizedResponse(userName, request.MethodArn)
                : ApiGatewayResponseBuilder.UnauthorizedResponse("User not authorized to access this resource");
        }
        catch (Exception e)
        {
            Logger.LogError(e, $"Error occured in Lambda Custom Authorization");
            return ApiGatewayResponseBuilder.UnauthorizedResponse(e.Message);
        }
    }

    internal static bool IsAllowed(Dictionary<string, List<string>> permissions, string actionId, IEnumerable<string> groups)
    {
        return permissions.TryGetValue(actionId, out var allowedRoles)
               && groups.Any(g => allowedRoles.Contains(g, StringComparer.Ordinal));
    }

    internal static string StripBearerPrefix(string authorizationHeader)
    {
        var value = authorizationHeader.Trim();
        const string bearerPrefix = "Bearer ";
        return value.StartsWith(bearerPrefix, StringComparison.OrdinalIgnoreCase)
            ? value[bearerPrefix.Length..].Trim()
            : value;
    }
}
