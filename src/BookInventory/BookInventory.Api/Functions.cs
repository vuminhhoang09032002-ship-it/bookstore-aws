using Amazon.Lambda.Annotations;
using Amazon.Lambda.Annotations.APIGateway;
using Amazon.Lambda.APIGatewayEvents;
using Amazon.S3;
using Amazon.S3.Model;
using AWS.Lambda.Powertools.Logging;
using AWS.Lambda.Powertools.Metrics;
using AWS.Lambda.Powertools.Tracing;
using BookInventory.Api.Extensions;
using BookInventory.Common;
using BookInventory.Models;
using BookInventory.Service;
using BookInventory.Service.Exceptions;
using FluentValidation;
using System.Net;
using System.Text.Json.Serialization;
using Amazon.Lambda.Core;
using Amazon.Lambda.SQSEvents;
using Metrics = AWS.Lambda.Powertools.Metrics.Metrics;

[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]
namespace BookInventory.Api;

[JsonSerializable(typeof(CreateBookDto))]
[JsonSerializable(typeof(APIGatewayProxyRequest))]
[JsonSerializable(typeof(APIGatewayProxyResponse))]
[JsonSerializable(typeof(ApiWrapper<string>))]
[JsonSerializable(typeof(ApiWrapper<BookDto>))]
[JsonSerializable(typeof(ApiWrapper<List<BookDto>>))]
[JsonSerializable(typeof(ApiWrapper<BookQueryResponse>))]
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(Dictionary<string, object>))]
[JsonSerializable(typeof(SQSEvent))]

public class Functions
{
    private readonly IBookInventoryService bookInventoryService;
    private readonly IValidator<CreateBookDto> createBookValidator;
    private readonly IValidator<UpdateBookDto> updateBookValidator;
    private readonly IAmazonS3 s3Client;
    private readonly string bucketName;
    private const double DefaultExpiryDuration = 5; //minutes
    private readonly double expiryDuration;

    private static readonly Dictionary<string, string> AllowedImageContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        { ".jpg", "image/jpeg" },
        { ".png", "image/png" }
    };

    public Functions(IBookInventoryService bookInventoryService, IValidator<CreateBookDto> createBookValidator, IValidator<UpdateBookDto> updateBookValidator, IAmazonS3 s3Client)
    {
        this.bookInventoryService = bookInventoryService;
        this.createBookValidator = createBookValidator;
        this.updateBookValidator = updateBookValidator;
        this.s3Client = s3Client;
        bucketName = Environment.GetEnvironmentVariable("S3_BUCKET_NAME")!;
        expiryDuration = double.TryParse(Environment.GetEnvironmentVariable("EXPIRY_DURATION"), out var configuredExpiry) && configuredExpiry > 0
            ? configuredExpiry
            : DefaultExpiryDuration;
    }

    [LambdaFunction]
    [RestApi(LambdaHttpMethod.Get, "/books")]
    [Tracing(CaptureMode = TracingCaptureMode.Error)]
    [Logging(ClearState = true)]
    public async Task<APIGatewayProxyResponse> ListBooks([FromQuery] int pageSize = 10, [FromQuery] string cursor = null)
    {
        cursor.AddObservabilityTag("ListBooks");
        try
        {
            var response = await this.bookInventoryService.ListAllBooksAsync(
                pageSize,
                cursor);
            return ApiGatewayResponseBuilder.Build(
                HttpStatusCode.OK,
                response);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, $"Error occured while listing books for cursor {cursor}");
            return ApiGatewayResponseBuilder.Build(HttpStatusCode.InternalServerError, "Error occured while listing books");
        }
    }

    [LambdaFunction]
    [RestApi(LambdaHttpMethod.Get, "/books/{id}")]
    [Tracing(CaptureMode = TracingCaptureMode.Error)]
    [Logging(ClearState = true, LogEvent = true)]
    public async Task<APIGatewayProxyResponse> GetBook(string id)
    {
        Logger.LogInformation($"Book search for id {id}");
        if (string.IsNullOrWhiteSpace(id))
        {
            return ApiGatewayResponseBuilder.Build(HttpStatusCode.BadRequest, "Id cannot be null");
        }
        id.AddObservabilityTag("BookId");
        try
        {
            var book = await this.bookInventoryService.GetBookByIdAsync(id);

            if (book == null)
            {
                return ApiGatewayResponseBuilder.Build(HttpStatusCode.NotFound, $"Book not found for id {id}");
            }

            return ApiGatewayResponseBuilder.Build(HttpStatusCode.OK, book);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, $"Error occured while getting book {id}");
            return ApiGatewayResponseBuilder.Build(HttpStatusCode.InternalServerError, "Error occured while getting book");
        }
    }

    [LambdaFunction]
    [RestApi(LambdaHttpMethod.Post, "/books")]
    [Tracing(CaptureMode = TracingCaptureMode.Error)]
    [Logging(ClearState = true, LogEvent = true)]
    [Metrics(Namespace = "BookInventory")]
    public async Task<APIGatewayProxyResponse> AddBook([FromBody] CreateBookDto bookDto)
    {
        var validationResult = createBookValidator.Validate(bookDto);
        if (!validationResult.IsValid)
        {
            return ApiGatewayResponseBuilder.Build(HttpStatusCode.BadRequest, validationResult.GetErrorMessage());
        }
        bookDto.Name.AddObservabilityTag("CreateBook");
        try
        {
            var bookId = await this.bookInventoryService.AddBookAsync(bookDto);
            Metrics.AddMetric("BookCreated", 1, MetricUnit.Count);
            return ApiGatewayResponseBuilder.Build(HttpStatusCode.Created, bookId);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Error occured while adding book");
            return ApiGatewayResponseBuilder.Build(HttpStatusCode.InternalServerError, "Error occured while adding book");
        }
    }

    [LambdaFunction]
    [RestApi(LambdaHttpMethod.Put, "/books/{id}")]
    [Tracing(CaptureMode = TracingCaptureMode.Error)]
    [Logging(ClearState = true, LogEvent = true)]
    public async Task<APIGatewayProxyResponse> UpdateBook(string id, [FromBody] UpdateBookDto bookDto)
    {
        var validationResult = updateBookValidator.Validate(bookDto);
        if (!validationResult.IsValid)
        {
            return ApiGatewayResponseBuilder.Build(HttpStatusCode.BadRequest, validationResult.GetErrorMessage());
        }
        id.AddObservabilityTag("UpdateBook");
        try
        {
            await this.bookInventoryService.UpdateBookAsync(id, bookDto);
        }
        catch (ProductNotFoundException ex)
        {
            return ApiGatewayResponseBuilder.Build(HttpStatusCode.NotFound, ex.Message);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, $"Error occured while updating book {id}");
            return ApiGatewayResponseBuilder.Build(HttpStatusCode.InternalServerError, "Error occured while updating book");
        }
        return ApiGatewayResponseBuilder.Build(HttpStatusCode.NoContent);
    }

    [LambdaFunction]
    [RestApi(LambdaHttpMethod.Delete, "/books/{id}")]
    [Tracing(CaptureMode = TracingCaptureMode.Error)]
    [Logging(ClearState = true, LogEvent = true)]
    public async Task<APIGatewayProxyResponse> DeleteBook(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return ApiGatewayResponseBuilder.Build(HttpStatusCode.BadRequest, "Id cannot be null");
        }
        id.AddObservabilityTag("DeleteBook");
        try
        {
            await this.bookInventoryService.DeleteBookAsync(id);
        }
        catch (ProductNotFoundException ex)
        {
            return ApiGatewayResponseBuilder.Build(HttpStatusCode.NotFound, ex.Message);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, $"Error occured while deleting book {id}");
            return ApiGatewayResponseBuilder.Build(HttpStatusCode.InternalServerError, "Error occured while deleting book");
        }
        return ApiGatewayResponseBuilder.Build(HttpStatusCode.NoContent);
    }

    [LambdaFunction()]
    [RestApi(LambdaHttpMethod.Get, "/books/{id}/{fileName}")]
    [Tracing]
    [Logging(LogEvent = true)]
    public async Task<APIGatewayProxyResponse> GetCoverPageUpload(string id, string fileName)
    {
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(fileName))
        {
            return ApiGatewayResponseBuilder.Build(HttpStatusCode.BadRequest, "Book id and file name are required");
        }

        string extension = Path.GetExtension(fileName);
        if (!AllowedImageContentTypes.TryGetValue(extension, out var contentType))
        {
            return ApiGatewayResponseBuilder.Build(HttpStatusCode.BadRequest, "Only .jpg and .png file is allowed");
        }

        try
        {
            var book = await this.bookInventoryService.GetBookByIdAsync(id);
            if (book == null)
            {
                return ApiGatewayResponseBuilder.Build(HttpStatusCode.NotFound, $"Book not found for id {id}");
            }

            var request = new GetPreSignedUrlRequest
            {
                BucketName = bucketName,
                Key = $"{id}/{fileName}",
                Verb = HttpVerb.PUT,
                ContentType = contentType, // client must send the same Content-Type header when uploading
                Expires = DateTime.UtcNow.AddMinutes(expiryDuration)
            };

            var preSignedUrl = await this.s3Client.GetPreSignedURLAsync(request);
            return ApiGatewayResponseBuilder.Build(HttpStatusCode.OK, preSignedUrl);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, $"Error occured while generating upload url for book {id}");
            return ApiGatewayResponseBuilder.Build(HttpStatusCode.InternalServerError, "Error occured while generating upload url");
        }
    }
}