using LabApp.Controllers;
using LabApp.Models;
using Microsoft.AspNetCore.Mvc;

namespace LabApp.Tests;

public class BookControllerTests
{
    private readonly InMemoryBookService _service = new();
    private readonly BookController _sut;

    public BookControllerTests()
    {
        // Drugi parametr (IAuthorizationService) nie jest używany przez Create i Details
        _sut = new BookController(_service, null!);
    }

    // Test #5
    [Fact]
    public async Task Create_InvalidModel_ReturnsFormAndDoesNotSave()
    {
        _sut.ModelState.AddModelError("Title", "Tytuł jest wymagany"); // walidację wykonuje MVC – w teście ustawiamy ręcznie

        var result = await _sut.Create(new BookFormViewModel { Title = "", Isbn = "9780306406157", Author = "X" });

        var view = Assert.IsType<ViewResult>(result);
        Assert.Null(view.ViewName); // return View(vm) -> domyślny widok Create.cshtml
        Assert.IsType<BookFormViewModel>(view.Model);
        Assert.Equal(3, _service.Count); // nic nie dodano
    }

    // Test #6* (dodatkowy)
    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(99)]
    public async Task Details_MissingId_ReturnsNotFound(int id)
    {
        var result = await _sut.Details(id);
        Assert.IsType<NotFoundResult>(result);
    }
}