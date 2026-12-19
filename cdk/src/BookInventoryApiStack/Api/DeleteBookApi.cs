namespace BookInventoryApiStack.Api;

using Amazon.CDK.AWS.Lambda;

using Constructs;

using SharedConstructs;

public class DeleteBookApi : Construct
{
    public Function Function { get; }

    public DeleteBookApi(Construct scope, string id, BookInventoryServiceStackProps props) : base(
        scope,
        id)
    {
        this.Function = new LambdaFunction(
            this,
            $"{Constants.DELETE_BOOK_API}{props.PostFix}",
            new LambdaFunctionProps("./src/BookInventory/BookInventory.Api")
            {
                Handler = "BookInventory.Api::BookInventory.Api.Functions_DeleteBook_Generated::DeleteBook",
                Environment = new Dictionary<string, string>(3)
                {
                    { "POWERTOOLS_SERVICE_NAME", Constants.DELETE_BOOK_API },
                    { "POWERTOOLS_METRICS_NAMESPACE", Constants.DELETE_BOOK_API },
                    { "POWERTOOLS_LOGGER_LOG_EVENT", "true" },
                    { "IS_POSTFIX", string.IsNullOrWhiteSpace(props.PostFix)?"false":"true" },
                    { "TABLE_NAME", props.Table }
                }
            }).Function;
    }
}