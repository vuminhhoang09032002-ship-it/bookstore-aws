using Amazon.CDK;
using Amazon.CDK.AWS.APIGateway;
using Amazon.CDK.AWS.CloudWatch;
using Amazon.CDK.AWS.SQS;
using Amazon.CDK.AWS.Cognito;
using Amazon.CDK.AWS.DynamoDB;
using Amazon.CDK.AWS.IAM;
using Amazon.CDK.AWS.Logs;
using Amazon.CDK.AWS.S3;
using Amazon.CDK.AWS.SSM;
using BookInventoryApiStack.Api;
using Authorizer = BookInventoryApiStack.Api.Authorizer;
using Construct = Constructs.Construct;


namespace BookInventoryApiStack;

public sealed class BookInventoryServiceStack : Stack
{
    internal BookInventoryServiceStack(
        Construct scope,
        string id,
        BookInventoryServiceStackProps apiProps,
        IStackProps? props = null) : base(
        scope,
        id,
        props)
    {
        string servicePrefix = "BookInventoryService";
        // Browser origin allowed to call the API and upload cover images (cdk.json context "allowedOrigin")
        string allowedOrigin = this.Node.TryGetContext("allowedOrigin") as string ?? "http://localhost:3000";

        // S3 bucket
        var bookInventoryBucket = new Bucket(this, $"{servicePrefix.ToLower()}-coverpage-images{apiProps.PostFix}",
            new BucketProps
            {
                BucketName =
                    $"bookinventory-coverpage-images-{Stack.Of(this).Account}-{Stack.Of(this).Region}{apiProps.PostFix}",
                Versioned = true,
                // The browser uploads covers straight to S3 with the presigned PUT URL
                Cors =
                [
                    new CorsRule
                    {
                        AllowedOrigins = [allowedOrigin],
                        AllowedMethods = [HttpMethods.PUT],
                        AllowedHeaders = ["Content-Type"],
                        MaxAge = 300
                    }
                ],
                RemovalPolicy = string.IsNullOrWhiteSpace(apiProps.PostFix)
                    ? RemovalPolicy.RETAIN
                    : RemovalPolicy.DESTROY // Destroy in postfix environment
            });

        //Database
        var bookInventory = new Table(this, $"{servicePrefix}-BookInventoryTable{apiProps.PostFix}", new TableProps
        {
            TableName = $"BookInventory{apiProps.PostFix}",
            PartitionKey = new Amazon.CDK.AWS.DynamoDB.Attribute { Name = "BookId", Type = AttributeType.STRING },
            BillingMode = BillingMode.PAY_PER_REQUEST,
            RemovalPolicy = string.IsNullOrWhiteSpace(apiProps.PostFix)
                ? RemovalPolicy.RETAIN
                : RemovalPolicy.DESTROY // Destroy in postfix environment

        });
        bookInventory.AddGlobalSecondaryIndex(new GlobalSecondaryIndexProps()
        {
            IndexName = "GSI1",
            PartitionKey = new Amazon.CDK.AWS.DynamoDB.Attribute()
            {
                Name = "GSI1PK",
                Type = AttributeType.STRING
            },
            SortKey = new Amazon.CDK.AWS.DynamoDB.Attribute()
            {
                Name = "GSI1SK",
                Type = AttributeType.STRING
            },
        });

        // Image Validation Stack
        var imageValidationConstruct = new ImageValidationConstruct(this, $"ImageValidationConstruct{apiProps.PostFix}",
            new ImageValidationConstructProps(servicePrefix, apiProps.PostFix, bookInventoryBucket, bookInventory));

        // Retrieve user pool info from ssm
        var userPoolParameterValue =
            StringParameter.ValueForStringParameter(this, $"/bookstore/authentication/user-pool-id{apiProps.PostFix}");

        var userPool =
            UserPool.FromUserPoolArn(this, $"{servicePrefix}-UserPool{apiProps.PostFix}", userPoolParameterValue);

        _ = new CfnOutput(
            this,
            $"{servicePrefix}-User-Pool-Id{apiProps.PostFix}",
            new CfnOutputProps
            {
                Value = userPool.UserPoolId,
                ExportName = $"{servicePrefix}-UserPool{apiProps.PostFix}",
                Description = "UserPool"
            });
        var userPoolClientParameterValue =
            StringParameter.ValueForStringParameter(this,
                $"/bookstore/authentication/user-pool-client-id{apiProps.PostFix}");

        _ = new CfnOutput(
            this,
            $"{servicePrefix}-User-Pool-Client-Id{apiProps.PostFix}",
            new CfnOutputProps
            {
                Value = userPoolClientParameterValue,
                ExportName = $"{servicePrefix}-UserPool-Client{apiProps.PostFix}",
                Description = "UserPoolClientId"
            });

        var bookInventoryServiceStackProps = new BookInventoryServiceStackProps(apiProps.PostFix)
        {
            BucketName = bookInventoryBucket.BucketName,
            UserPoolId = userPool.UserPoolId,
            UserPoolClientId = userPoolClientParameterValue,
            Table = bookInventory.TableName
        };

        //Lambda Functions
        var getBookApi = new GetBookApi(
            this,
            $"GetBookEndpoint{apiProps.PostFix}",
            bookInventoryServiceStackProps);

        var addBooksApi = new AddBookApi(
            this,
            $"AddBooksEndpoint{apiProps.PostFix}",
            bookInventoryServiceStackProps);

        var listBooks = new ListBooksApi(
            this,
            $"ListBooksEndpoint{apiProps.PostFix}",
            bookInventoryServiceStackProps);

        var updateBooksApi = new UpdateBookApi(
            this,
            $"UpdateBooksEndpoint{apiProps.PostFix}",
            bookInventoryServiceStackProps);

        var deleteBooksApi = new DeleteBookApi(
            this,
            $"DeleteBooksEndpoint{apiProps.PostFix}",
            bookInventoryServiceStackProps);

        var getCoverPageUploadApi = new GetCoverPageUploadApi(
            this,
            $"GeneratePreSignedURLEndpoint{apiProps.PostFix}",
            bookInventoryServiceStackProps);

        // Configure Authorization Policies (enforced by the Lambda authorizer)
        var apiAuthConfig = new List<ApiEndpointConfig>
        {
            new()
            {
                Path = "/books/{id}/{fileName}",
                Method = "GET",
                AllowedRoles = new List<string> { "Customer" }
            },
            new()
            {
                Path = "/books/{id}",
                Method = "PUT",
                AllowedRoles = new List<string> { "Customer", "Admin" }
            },
            new()
            {
                Path = "/books/{id}",
                Method = "DELETE",
                AllowedRoles = new List<string> { "Admin" }
            },
            new()
            {
                Path = "/books",
                Method = "POST",
                AllowedRoles = new List<string> { "Customer" }
            }
        };

        // Role permissions passed to the Lambda authorizer: "<method> <path>" -> allowed Cognito groups
        bookInventoryServiceStackProps.RolePermissions = System.Text.Json.JsonSerializer.Serialize(
            apiAuthConfig.ToDictionary(
                endpoint => $"{endpoint.Method.ToLower()} {endpoint.Path}",
                endpoint => endpoint.AllowedRoles));

        // Authorizer for API Gateway
        var authorizer = new Authorizer(this, $"BookInventoryAuthorizer{apiProps.PostFix}",
            bookInventoryServiceStackProps);

        //Api
        var api = new SharedConstructs.Api(
                this,
                $"BookInventoryApi{apiProps.PostFix}",
                new RestApiProps
                {
                    RestApiName = $"BookInventoryApi{apiProps.PostFix}",
                    DeployOptions = new StageOptions
                    {
                        AccessLogDestination =
                            new LogGroupLogDestination(new LogGroup(this, $"BookInventoryLogGroup{apiProps.PostFix}")),
                        AccessLogFormat = AccessLogFormat.JsonWithStandardFields(),
                        TracingEnabled = true,
                        LoggingLevel = MethodLoggingLevel.INFO
                    },
                    EndpointConfiguration = new EndpointConfiguration
                    {
                        Types = [EndpointType.REGIONAL]
                    },
                    // CORS preflight (OPTIONS) for browser clients; Lambda responses add Access-Control-Allow-Origin
                    DefaultCorsPreflightOptions = new CorsOptions
                    {
                        AllowOrigins = [allowedOrigin],
                        AllowMethods = Cors.ALL_METHODS,
                        AllowHeaders = ["Content-Type", "Authorization"]
                    }
                })
            .WithCognito(authorizer.Function)
            .WithEndpoint(
                "/books/{id}",
                HttpMethod.Get,
                getBookApi.Function,
                false) // Get Book by id, no auth
            .WithEndpoint(
                "/books",
                HttpMethod.Post,
                addBooksApi.Function) // Add Book, Customer
            .WithEndpoint(
                "/books",
                HttpMethod.Get,
                listBooks.Function,
                false) // List books, no auth
            .WithEndpoint(
                "/books/{id}",
                HttpMethod.Put,
                updateBooksApi.Function) // Update Book, Admin
            .WithEndpoint(
                "/books/{id}",
                HttpMethod.Delete,
                deleteBooksApi.Function) // Delete Book, Admin
            .WithEndpoint(
                "/books/{id}/{fileName}",
                HttpMethod.Get,
                getCoverPageUploadApi.Function); // Cover page image, Customer

        // Errors produced by API Gateway itself (authorizer deny, 4xx/5xx) also need CORS headers,
        // otherwise the browser hides the real status code from the frontend.
        foreach (var (responseId, responseType) in new[] { ("Default4xxCors", ResponseType_.DEFAULT_4XX), ("Default5xxCors", ResponseType_.DEFAULT_5XX) })
        {
            api.AddGatewayResponse(responseId, new GatewayResponseOptions
            {
                Type = responseType,
                ResponseHeaders = new Dictionary<string, string>
                {
                    { "Access-Control-Allow-Origin", $"'{allowedOrigin}'" }
                }
            });
        }

        //Grant DynamoDB Permission
        bookInventory.GrantReadData(getBookApi.Function.Role!);
        bookInventory.GrantReadData(listBooks.Function.Role!);
        bookInventory.GrantWriteData(addBooksApi.Function.Role!);
        bookInventory.GrantReadWriteData(updateBooksApi.Function.Role!);
        bookInventory.GrantReadWriteData(deleteBooksApi.Function.Role!);
        bookInventory.GrantReadData(getCoverPageUploadApi.Function.Role!);
        bookInventoryBucket.GrantPut(getCoverPageUploadApi.Function.Role!);

        // Lambda responses send Access-Control-Allow-Origin from ALLOWED_ORIGIN (see ApiGatewayResponseBuilder)
        foreach (var function in new[] { getBookApi.Function, addBooksApi.Function, listBooks.Function, updateBooksApi.Function, deleteBooksApi.Function, getCoverPageUploadApi.Function })
        {
            function.AddEnvironment("ALLOWED_ORIGIN", allowedOrigin);
        }

        // Alarms (state only, no notification). 1 + 8 DLQ metrics + 1 = 10 alarm metrics, the CloudWatch free tier.
        _ = new Alarm(this, $"LambdaErrorsAlarm{apiProps.PostFix}", new AlarmProps
        {
            AlarmName = $"BookInventory-LambdaErrors{apiProps.PostFix}",
            AlarmDescription = "At least one Lambda invocation failed in the account in the last 5 minutes",
            Metric = new Metric(new MetricProps { Namespace = "AWS/Lambda", MetricName = "Errors", Statistic = "Sum", Period = Duration.Minutes(5) }),
            Threshold = 1,
            EvaluationPeriods = 1,
            ComparisonOperator = ComparisonOperator.GREATER_THAN_OR_EQUAL_TO_THRESHOLD,
            TreatMissingData = TreatMissingData.NOT_BREACHING
        });

        // Every LambdaFunction has an on-failure DLQ; alarm when any of them holds a message
        var dlqMetrics = this.Node.FindAll().OfType<Queue>()
            .Select((queue, i) => (Key: $"q{i}", Metric: queue.MetricApproximateNumberOfMessagesVisible(new MetricOptions { Statistic = "Maximum", Period = Duration.Minutes(5) })))
            .ToDictionary(x => x.Key, x => (IMetric)x.Metric);
        _ = new Alarm(this, $"DlqMessagesAlarm{apiProps.PostFix}", new AlarmProps
        {
            AlarmName = $"BookInventory-DLQMessages{apiProps.PostFix}",
            AlarmDescription = "A Lambda dead-letter queue has messages (failed async invocations)",
            Metric = new MathExpression(new MathExpressionProps
            {
                Expression = string.Join("+", dlqMetrics.Keys.Select(k => $"FILL({k},0)")),
                UsingMetrics = dlqMetrics,
                Period = Duration.Minutes(5)
            }),
            Threshold = 1,
            EvaluationPeriods = 1,
            ComparisonOperator = ComparisonOperator.GREATER_THAN_OR_EQUAL_TO_THRESHOLD,
            TreatMissingData = TreatMissingData.NOT_BREACHING
        });

        _ = new Alarm(this, $"Api5xxAlarm{apiProps.PostFix}", new AlarmProps
        {
            AlarmName = $"BookInventory-Api5xx{apiProps.PostFix}",
            AlarmDescription = "The API returned 5xx errors in the last 5 minutes",
            Metric = api.MetricServerError(new MetricOptions { Statistic = "Sum", Period = Duration.Minutes(5) }),
            Threshold = 1,
            EvaluationPeriods = 1,
            ComparisonOperator = ComparisonOperator.GREATER_THAN_OR_EQUAL_TO_THRESHOLD,
            TreatMissingData = TreatMissingData.NOT_BREACHING
        });

        _ = new CfnOutput(
            this,
            $"{servicePrefix}-APIEndpointOutput{apiProps.PostFix}",
            new CfnOutputProps
            {
                Value = api.Url,
                ExportName = $"{servicePrefix}-ApiEndpoint{apiProps.PostFix}",
                Description = "Endpoint of the Book Inventory API"
            });
    }
}