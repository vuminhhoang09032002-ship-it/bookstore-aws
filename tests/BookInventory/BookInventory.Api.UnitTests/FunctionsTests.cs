using Amazon.S3;
using BookInventory.Api.Validators;
using BookInventory.Common;
using BookInventory.Models;
using BookInventory.Service;
using BookInventory.Service.Exceptions;
using FakeItEasy;
using FluentAssertions;
using FluentValidation;
using System.Net;
using System.Text.Json;
using Xunit;

namespace BookInventory.Api.UnitTests;

public class FunctionsTests
{
    private readonly IBookInventoryService bookInventoryService;
    private readonly IValidator<CreateBookDto> createBookValidator;
    private readonly IValidator<UpdateBookDto> updateBookValidator;
    private readonly Functions sut;
    private readonly IAmazonS3 s3Client;

    public FunctionsTests()
    {
        Environment.SetEnvironmentVariable("POWERTOOLS_SERVICE_NAME", "BookInventory");
        Environment.SetEnvironmentVariable("POWERTOOLS_METRICS_NAMESPACE", "BookInventoryMetrics");
        this.bookInventoryService = A.Fake<IBookInventoryService>();
        this.createBookValidator = new CreateBookDtoValidator();
        this.updateBookValidator = new UpdateBookDtoValidator();
        this.s3Client = A.Fake<IAmazonS3>();
        this.sut = new Functions(this.bookInventoryService, this.createBookValidator, this.updateBookValidator, s3Client);
    }

    [Fact]
    public async Task GetBook_WhenRequestIsValid_ShouldRespondSearchResult()
    {
        // Arrange
        A.CallTo(() => this.bookInventoryService.GetBookByIdAsync("8274dcb1-e651-41b4-98c6-d416e8b59fab"))
            .Returns(new BookDto() { BookId = "8274dcb1-e651-41b4-98c6-d416e8b59fab", Name = "History", Author = "Bob", BookType = "Old", Condition = "Like New" });

        // Act
        var response = await this.sut.GetBook("8274dcb1-e651-41b4-98c6-d416e8b59fab");

        // Assert
        response.Should().NotBeNull();
        response.StatusCode.Should().Be((int)HttpStatusCode.OK);
        response.Body.Should().NotBeNull();
        var apiWrapperResponse = JsonSerializer.Deserialize<ApiWrapper<Book>>(response.Body);
        apiWrapperResponse.Should().NotBeNull();
        apiWrapperResponse!.Data.Should().NotBeNull();
        apiWrapperResponse.Data.Name.Should().Be("History");
        A.CallTo(() => this.bookInventoryService.GetBookByIdAsync("8274dcb1-e651-41b4-98c6-d416e8b59fab")).MustHaveHappenedOnceExactly();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task GetBook_WhenRequestIsInvalid_ShouldRespondBadRequest(string? id)
    {
        // Act
        var response = await this.sut.GetBook(id);

        // Assert
        response.Should().NotBeNull();
        response.StatusCode.Should().Be((int)HttpStatusCode.BadRequest);
        A.CallTo(() => this.bookInventoryService.GetBookByIdAsync(A.Dummy<string>())).MustNotHaveHappened();
    }

    [Fact]
    public async Task GetBook_WhenRequestIsInvalid_ShouldRespondNotFound()
    {
        // Arrange
        BookDto? bookDto = null;
        A.CallTo(() => this.bookInventoryService.GetBookByIdAsync("8274dcb1-e651-41b4-98c6-d416e8b59fab"))
            .Returns(bookDto);

        // Act
        var response = await this.sut.GetBook("8274dcb1-e651-41b4-98c6-d416e8b59fab");

        // Assert
        response.Should().NotBeNull();
        response.StatusCode.Should().Be((int)HttpStatusCode.NotFound);
        A.CallTo(() => this.bookInventoryService.GetBookByIdAsync("8274dcb1-e651-41b4-98c6-d416e8b59fab")).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task AddBook_WhenRequestIsValid_ShouldCreateBook()
    {
        // Arrange
        string bookId = Guid.NewGuid().ToString();
        CreateBookDto book = new()
        {
            Name = "2020: The Apocalypse",
            Author = "Li Juan",
            ISBN = "6556784356",
            BookType = "Hardcover",
            Condition = "Like New",
            Genre = "Mystery, Thriller & Suspense",
            Publisher = "Arcadia Books",
            Price = 10,
            Quantity = 1,
            Summary = "Sample book"
        };
        A.CallTo(() => this.bookInventoryService.AddBookAsync(book)).Returns(bookId);

        // Act
        var response = await this.sut.AddBook(book);

        // Assert
        response.Should().NotBeNull();
        response.StatusCode.Should().Be((int)HttpStatusCode.Created);
        response.Body.Should().NotBeNull();
        var apiWrapperResponse = JsonSerializer.Deserialize<ApiWrapper<string>>(response.Body);
        apiWrapperResponse.Should().NotBeNull();
        apiWrapperResponse!.Data.Should().NotBeNull();
        apiWrapperResponse.Data.Should().Be(bookId);
        A.CallTo(() => this.bookInventoryService.AddBookAsync(
            A<CreateBookDto>.That.Matches(x => x.Name == book.Name
            && x.Author == book.Author
            && x.ISBN == book.ISBN
            && x.BookType == book.BookType
            && x.Condition == book.Condition
            && x.Genre == book.Genre
            && x.Publisher == book.Publisher
            && x.Price == book.Price
            && x.Quantity == book.Quantity
            && x.Summary == book.Summary
            ))).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task AddBook_WhenRequestIsInvalid_ShouldRespondBadRequest()
    {
        // Arrange
        CreateBookDto createBookDto = new();

        // Act
        var response = await this.sut.AddBook(createBookDto);

        // Assert
        response.Should().NotBeNull();
        response.StatusCode.Should().Be((int)HttpStatusCode.BadRequest);
        A.CallTo(() => this.bookInventoryService.AddBookAsync(A<CreateBookDto>.Ignored)).MustNotHaveHappened();
    }

    [Fact]
    public async Task UpdateBook_WhenRequestIsValid_ShouldUpdateBook()
    {
        // Arrange
        string bookId = Guid.NewGuid().ToString();
        UpdateBookDto book = new()
        {
            Name = "2020: The Apocalypse",
            Author = "Li Juan",
            ISBN = "6556784356",
            BookType = "Hardcover",
            Condition = "Like New",
            Genre = "Mystery, Thriller & Suspense",
            Publisher = "Arcadia Books",
            Price = 10,
            Quantity = 1,
            Summary = "Sample book"
        };
        A.CallTo(() => this.bookInventoryService.UpdateBookAsync(bookId, book)).Returns(Task.CompletedTask);

        // Act
        var response = await this.sut.UpdateBook(bookId, book);

        // Assert
        response.Should().NotBeNull();
        response.StatusCode.Should().Be((int)HttpStatusCode.NoContent);
        A.CallTo(() => this.bookInventoryService.UpdateBookAsync(bookId,
            A<UpdateBookDto>.That.Matches(x => x.Name == book.Name
            && x.Author == book.Author
            && x.ISBN == book.ISBN
            && x.BookType == book.BookType
            && x.Condition == book.Condition
            && x.Genre == book.Genre
            && x.Publisher == book.Publisher
            && x.Price == book.Price
            && x.Quantity == book.Quantity
            && x.Summary == book.Summary
            ))).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task UpdateBook_WhenRequestIsInvalid_ShouldRespondBadRequest()
    {
        // Arrange
        string bookId = Guid.NewGuid().ToString();
        UpdateBookDto book = new();

        // Act
        var response = await this.sut.UpdateBook(bookId, book);

        // Assert
        response.Should().NotBeNull();
        response.StatusCode.Should().Be((int)HttpStatusCode.BadRequest);
        A.CallTo(() => this.bookInventoryService.UpdateBookAsync(A<string>._, A<UpdateBookDto>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task UpdateBook_WhenRequestIsInvalid_ShouldRespondNotFound()
    {
        // Arrange
        string bookId = Guid.NewGuid().ToString();
        UpdateBookDto book = new()
        {
            Name = "2020: The Apocalypse",
            Author = "Li Juan",
            ISBN = "6556784356",
            BookType = "Hardcover",
            Condition = "Like New",
            Genre = "Mystery, Thriller & Suspense",
            Publisher = "Arcadia Books",
            Price = 10,
            Quantity = 1,
            Summary = "Sample book"
        };
        A.CallTo(() => this.bookInventoryService.UpdateBookAsync(bookId, book)).Throws(new ProductNotFoundException($"Book not found for id {bookId}", bookId));

        // Act
        var response = await this.sut.UpdateBook(bookId, book);

        // Assert
        response.Should().NotBeNull();
        response.StatusCode.Should().Be((int)HttpStatusCode.NotFound);
        A.CallTo(() => this.bookInventoryService.UpdateBookAsync(A<string>._, A<UpdateBookDto>._)).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task GetBook_WhenServiceThrows_ShouldRespondInternalServerError()
    {
        A.CallTo(() => this.bookInventoryService.GetBookByIdAsync(A<string>._)).Throws(new InvalidOperationException("DynamoDB down"));

        var response = await this.sut.GetBook("book-1");

        response.StatusCode.Should().Be((int)HttpStatusCode.InternalServerError);
        response.Body.Should().NotContain("DynamoDB down");
    }

    [Fact]
    public async Task AddBook_WhenServiceThrows_ShouldRespondInternalServerError()
    {
        A.CallTo(() => this.bookInventoryService.AddBookAsync(A<CreateBookDto>._)).Throws(new InvalidOperationException("DynamoDB down"));

        var response = await this.sut.AddBook(ValidCreateBookDto());

        response.StatusCode.Should().Be((int)HttpStatusCode.InternalServerError);
    }

    [Fact]
    public async Task UpdateBook_WhenServiceThrows_ShouldRespondInternalServerError()
    {
        A.CallTo(() => this.bookInventoryService.UpdateBookAsync(A<string>._, A<UpdateBookDto>._)).Throws(new InvalidOperationException("DynamoDB down"));

        var response = await this.sut.UpdateBook("book-1", ValidUpdateBookDto());

        response.StatusCode.Should().Be((int)HttpStatusCode.InternalServerError);
    }

    [Fact]
    public async Task Response_ShouldHaveContentTypeAndCorsHeaders()
    {
        A.CallTo(() => this.bookInventoryService.GetBookByIdAsync("book-1")).Returns(new BookDto { BookId = "book-1" });

        var response = await this.sut.GetBook("book-1");

        response.Headers.Should().ContainKey("Content-Type").WhoseValue.Should().Be("application/json");
        response.Headers.Should().ContainKey("Access-Control-Allow-Origin");
        response.Headers.Should().NotContainKey("ContentType");
    }

    [Theory]
    [InlineData("cover.png", "image/png")]
    [InlineData("cover.PNG", "image/png")]
    [InlineData("cover.jpg", "image/jpeg")]
    public async Task GetCoverPageUpload_WhenBookExists_ShouldSignUrlWithMatchingContentTypeAndDefaultExpiry(string fileName, string expectedContentType)
    {
        A.CallTo(() => this.bookInventoryService.GetBookByIdAsync("book-1")).Returns(new BookDto { BookId = "book-1" });
        Amazon.S3.Model.GetPreSignedUrlRequest? captured = null;
        A.CallTo(() => this.s3Client.GetPreSignedURLAsync(A<Amazon.S3.Model.GetPreSignedUrlRequest>._))
            .Invokes((Amazon.S3.Model.GetPreSignedUrlRequest r) => captured = r)
            .Returns("https://signed-url");

        var response = await this.sut.GetCoverPageUpload("book-1", fileName);

        response.StatusCode.Should().Be((int)HttpStatusCode.OK);
        captured.Should().NotBeNull();
        captured!.ContentType.Should().Be(expectedContentType);
        captured.Key.Should().Be($"book-1/{fileName}");
        // EXPIRY_DURATION is not set in tests: the 5 minute default must be used, not 0
        captured.Expires.Should().BeCloseTo(DateTime.UtcNow.AddMinutes(5), TimeSpan.FromSeconds(30));
    }

    [Fact]
    public async Task GetCoverPageUpload_WhenBookDoesNotExist_ShouldRespondNotFound()
    {
        A.CallTo(() => this.bookInventoryService.GetBookByIdAsync("missing")).Returns((BookDto?)null);

        var response = await this.sut.GetCoverPageUpload("missing", "cover.png");

        response.StatusCode.Should().Be((int)HttpStatusCode.NotFound);
        A.CallTo(() => this.s3Client.GetPreSignedURLAsync(A<Amazon.S3.Model.GetPreSignedUrlRequest>._)).MustNotHaveHappened();
    }

    [Theory]
    [InlineData("cover.gif")]
    [InlineData("cover")]
    public async Task GetCoverPageUpload_WhenExtensionNotAllowed_ShouldRespondBadRequest(string fileName)
    {
        var response = await this.sut.GetCoverPageUpload("book-1", fileName);

        response.StatusCode.Should().Be((int)HttpStatusCode.BadRequest);
    }

    [Fact]
    public void CreateBookValidator_ShouldAllowZeroQuantityAndRejectNegativeValues()
    {
        var zeroQuantity = ValidCreateBookDto();
        zeroQuantity.Quantity = 0;
        this.createBookValidator.Validate(zeroQuantity).IsValid.Should().BeTrue();

        var negativeQuantity = ValidCreateBookDto();
        negativeQuantity.Quantity = -1;
        this.createBookValidator.Validate(negativeQuantity).IsValid.Should().BeFalse();

        var negativePrice = ValidCreateBookDto();
        negativePrice.Price = -5;
        this.createBookValidator.Validate(negativePrice).IsValid.Should().BeFalse();
    }

    [Fact]
    public void UpdateBookValidator_ShouldAllowZeroQuantityAndRejectNegativeValues()
    {
        var zeroQuantity = ValidUpdateBookDto();
        zeroQuantity.Quantity = 0;
        this.updateBookValidator.Validate(zeroQuantity).IsValid.Should().BeTrue();

        var negativePrice = ValidUpdateBookDto();
        negativePrice.Price = -5;
        this.updateBookValidator.Validate(negativePrice).IsValid.Should().BeFalse();
    }

    private static CreateBookDto ValidCreateBookDto() => new()
    {
        Name = "2020: The Apocalypse",
        Author = "Li Juan",
        ISBN = "6556784356",
        BookType = "Hardcover",
        Condition = "Like New",
        Genre = "Mystery, Thriller & Suspense",
        Publisher = "Arcadia Books",
        Price = 10,
        Quantity = 1,
        Summary = "Sample book"
    };

    private static UpdateBookDto ValidUpdateBookDto() => new()
    {
        Name = "2020: The Apocalypse",
        Author = "Li Juan",
        ISBN = "6556784356",
        BookType = "Hardcover",
        Condition = "Like New",
        Genre = "Mystery, Thriller & Suspense",
        Publisher = "Arcadia Books",
        Price = 10,
        Quantity = 1,
        Summary = "Sample book"
    };

    [Fact]
    public async Task DeleteBook_WhenBookExists_ShouldRespondNoContent()
    {
        string bookId = Guid.NewGuid().ToString();

        var response = await this.sut.DeleteBook(bookId);

        response.StatusCode.Should().Be((int)HttpStatusCode.NoContent);
        A.CallTo(() => this.bookInventoryService.DeleteBookAsync(bookId)).MustHaveHappenedOnceExactly();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task DeleteBook_WhenIdIsMissing_ShouldRespondBadRequest(string? id)
    {
        var response = await this.sut.DeleteBook(id);

        response.StatusCode.Should().Be((int)HttpStatusCode.BadRequest);
        A.CallTo(() => this.bookInventoryService.DeleteBookAsync(A<string>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task DeleteBook_WhenBookNotFound_ShouldRespondNotFound()
    {
        string bookId = Guid.NewGuid().ToString();
        A.CallTo(() => this.bookInventoryService.DeleteBookAsync(bookId)).Throws(new ProductNotFoundException($"Book not found for id {bookId}", bookId));

        var response = await this.sut.DeleteBook(bookId);

        response.StatusCode.Should().Be((int)HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteBook_WhenServiceThrows_ShouldRespondInternalServerError()
    {
        A.CallTo(() => this.bookInventoryService.DeleteBookAsync(A<string>._)).Throws(new InvalidOperationException("DynamoDB down"));

        var response = await this.sut.DeleteBook("book-1");

        response.StatusCode.Should().Be((int)HttpStatusCode.InternalServerError);
    }
}
