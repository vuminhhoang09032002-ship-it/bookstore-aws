using System.Text.Json;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.DataModel;
using Amazon.DynamoDBv2.DocumentModel;
using Amazon.DynamoDBv2.Model;
using AWS.Lambda.Powertools.Logging;
using AWS.Lambda.Powertools.Tracing;
using BookInventory.Models;

namespace BookInventory.Repository;

public class BookInventoryRepository : IBookInventoryRepository
{
    private readonly IDynamoDBContext context;
    private readonly IAmazonDynamoDB client;
    private const int MAX_CONSECUTIVE_EMPTY_MONTHS = 12;
    private readonly bool isPostfix;
    private readonly string tableName;

    public BookInventoryRepository(IDynamoDBContext context, IAmazonDynamoDB client, IBookInventoryRepositoryOptions options)
    {
        this.context = context;
        this.client = client;
        isPostfix = options.IsPostFix;
        tableName = options.TableName;
        if (isPostfix)
        {
            Logger.LogInformation($"Postfix environment to query postfix table {tableName}");
        }
    }

    [Tracing]
    public async Task<Book?> GetByIdAsync(string bookId)
    {
        Logger.LogInformation($"Postfix environment {(isPostfix ? "true" : "false")} Table Name to override {tableName}");
        return await context.LoadAsync<Book>(bookId,
            isPostfix ?
                new DynamoDBOperationConfig
                {
                    OverrideTableName = tableName
                }
            : null);
    }

    [Tracing]
    public async Task SaveAsync(Book book)
    {
        await context.SaveAsync(book,
            isPostfix ?
                new DynamoDBOperationConfig
                {
                    OverrideTableName = tableName
                }
                : null);
    }

    [Tracing]
    public async Task DeleteAsync(string bookId)
    {
        await context.DeleteAsync<Book>(bookId,
            isPostfix ?
                new DynamoDBOperationConfig
                {
                    OverrideTableName = tableName
                }
                : null);
    }

    [Tracing]
    public async Task<ListResponse> List(int pageSize = 10, string cursor = null)
    {
        // Extract where to start information from the cursor
        ListResponse bookResponse = new ListResponse(cursor);

        // Books are partitioned by month (GSI1PK = yyyyMM). Walk back month by month until the page is full.
        // The search ends only after MAX_CONSECUTIVE_EMPTY_MONTHS months in a row had no books, so a gap
        // of a few quiet months no longer hides older books.
        int consecutiveEmptyMonths = 0;
        while (bookResponse.Books.Count < pageSize)
        {
            bool isStartOfMonth = string.IsNullOrWhiteSpace(bookResponse.Metadata.LastGsiPartition);
            Logger.LogInformation($"ExecuteQuery for the partition {bookResponse.Metadata.LastDate:yyyyMM}");
            var queryResponse = await this.ExecuteQuery(bookResponse, pageSize);

            // Construct output list. Update meta data based on the next page key
            this.ProcessResults(ref bookResponse, queryResponse);
            Logger.LogInformation($"ProcessResults Response: Count - {bookResponse.Books.Count} MetaData: {JsonSerializer.Serialize(bookResponse.Metadata)} PageSize: {pageSize}");

            if (queryResponse.Items.Count > 0)
            {
                consecutiveEmptyMonths = 0;
            }
            else if (isStartOfMonth)
            {
                consecutiveEmptyMonths++;
                if (consecutiveEmptyMonths >= MAX_CONSECUTIVE_EMPTY_MONTHS)
                {
                    Logger.LogInformation($"No books found in the last {MAX_CONSECUTIVE_EMPTY_MONTHS} months, end of the list is reached");
                    bookResponse.IsComplete = true;
                    break;
                }
            }
        }

        return bookResponse;
    }

    [Tracing]
    private void ProcessResults(ref ListResponse bookResponse, QueryResponse queryResponse)
    {
        Logger.LogInformation($"Processing results, QueryResponse contains {queryResponse.Items.Count} item(s)");

        var documents = queryResponse.Items
            .Select(Document.FromAttributeMap);

        var books = context.FromDocuments<Book>(documents);

        bookResponse.Books.AddRange(books);

        if (queryResponse.LastEvaluatedKey is null || queryResponse.LastEvaluatedKey.Count == 0)
        {
            Logger.LogInformation("End of the partition is reached, Reset cursor");
            bookResponse.Metadata.ResetPartitions(1);
        }
        else
        {
            Logger.LogInformation($"Update cursor: {JsonSerializer.Serialize(queryResponse.LastEvaluatedKey)}");
            bookResponse.Metadata.AddPartitions(queryResponse);
        }
    }

    [Tracing]
    private async Task<QueryResponse> ExecuteQuery(ListResponse bookResponse, int pageSize)
    {
        Logger.LogInformation(
            $"Executing query for listing books, for {bookResponse.Metadata.LastGsiPartition} and page size of {pageSize}");

        Dictionary<string, AttributeValue>? startKey = null;
        const string keyConditionExpression = "#gsi1pk = :gsi1pk";
        Dictionary<string, string> listAttributeNames = new(1) { { "#gsi1pk", "GSI1PK" } };
        var attributeValues = new Dictionary<string, AttributeValue>(1);

        // Query first page. Skip startkey, GSI1SK and PK (BookId)
        if (string.IsNullOrWhiteSpace(bookResponse.Metadata.LastGsiPartition))
        {
            attributeValues.Add(":gsi1pk", new AttributeValue(bookResponse.Metadata.LastDate.ToUniversalTime().ToString("yyyyMM")));
        }
        else
        {
            attributeValues.Add(":gsi1pk", new AttributeValue(bookResponse.Metadata.LastGsiPartition));
            startKey = new Dictionary<string, AttributeValue>()
            {
                { "GSI1PK", new AttributeValue(bookResponse.Metadata.LastGsiPartition) },
                { "GSI1SK", new AttributeValue(bookResponse.Metadata.LastGsiKey) },
                { "BookId", new AttributeValue(bookResponse.Metadata.LastGsiKey) } // for Paritition Key
            };
        }

        var queryRequest = new QueryRequest
        {
            TableName = tableName, // Always takes table name from environment variable irrespective of postfix
            KeyConditionExpression = keyConditionExpression,
            ExpressionAttributeNames = listAttributeNames,
            ExpressionAttributeValues = attributeValues,
            IndexName = "GSI1",
            Limit = (pageSize - bookResponse.Books.Count),
            ExclusiveStartKey = startKey
        };

        var queryResponse = await this.client.QueryAsync(queryRequest);
        Logger.LogInformation(
            $"Executing query for listing books, for {bookResponse.Metadata.LastGsiPartition} and {bookResponse.Metadata.LastGsiKey}. Next key page {JsonSerializer.Serialize(queryResponse.LastEvaluatedKey)}");
        return queryResponse;
    }
}