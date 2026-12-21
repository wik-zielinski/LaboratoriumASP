using LabApp.Areas.Gravity.Controllers.Api;
using Microsoft.AspNetCore.Mvc;

namespace LabApp.Tests;

public class PublishersApiControllerTests : IDisposable
{
    private readonly GravityTestDb _db = new(); // Arrange (dla każdego testu osobna baza)

    private async Task<List<PublisherOptionDto>> Search(string name, int limit = 20)
    {
        using var ctx = _db.CreateContext();
        var result = await new PublishersApiController(ctx).Search(name, limit); // Act
        var ok = Assert.IsType<OkObjectResult>(result.Result);                   // Assert: 200
        return Assert.IsAssignableFrom<IEnumerable<PublisherOptionDto>>(ok.Value).ToList();
    }

    // Test #1
    [Fact]
    public async Task Search_ReturnsMatchingPublishers_IgnoringCase_Sorted()
    {
        var list = await Search("harper");
        Assert.Equal(new[] { "HarperCollins", "Harpercollins Childrens Books" }, list.Select(p => p.Name));
    }

    // Test #2
    [Theory] // ten sam test dla wielu danych
    [InlineData("penguin", 1)]
    [InlineData("o", 3)]
    [InlineData("xyz", 0)] // brak dopasowań -> 200 i pusta tablica, nie 404
    public async Task Search_ReturnsExpectedCount(string name, int expected) =>
        Assert.Equal(expected, (await Search(name)).Count);

    // Test #3
    [Fact]
    public async Task Search_RespectsLimit() =>
        Assert.Single(await Search("o", limit: 1));

    // Test #4 (wymagany w tabeli E3)
    [Fact]
    public async Task Search_SkipsPublishersWithoutName()
    {
        var list = await Search("o"); // pasuje do 3 wydawców z nazwą, pomija rekord #5 z NULL bez wyjątku
        Assert.Equal(3, list.Count);
        Assert.DoesNotContain(list, p => p.Id == 5);
        Assert.All(list, p => Assert.False(string.IsNullOrWhiteSpace(p.Name)));
    }

    public void Dispose() => _db.Dispose();
    
    // Test #5 (Zadanie 4 dodatkowe do samodzielnego wykonania)
    [Fact]
    public async Task Search_EscapesLikeWildcards_PercentAndUnderscore()
    {
        using (var seedCtx = _db.CreateContext())
        {
            seedCtx.Publishers.AddRange(
                new LabApp.Areas.Gravity.Models.Publisher { PublisherId = 10, PublisherName = "100% Press" },
                new LabApp.Areas.Gravity.Models.Publisher { PublisherId = 11, PublisherName = "1000 Press" },
                new LabApp.Areas.Gravity.Models.Publisher { PublisherId = 12, PublisherName = "A_B Books" },
                new LabApp.Areas.Gravity.Models.Publisher { PublisherId = 13, PublisherName = "AXB Books" });
            seedCtx.SaveChanges();
        }

        var percentResults = await Search("100%");
        Assert.Equal(new[] { "100% Press" }, percentResults.Select(p => p.Name));

        var underscoreResults = await Search("a_b");
        Assert.Equal(new[] { "A_B Books" }, underscoreResults.Select(p => p.Name));
    }
}