using LabApp.Areas.Gravity.Controllers.Api;
using Microsoft.AspNetCore.Mvc;

namespace LabApp.Tests;

public class AuthorsApiControllerTests : IDisposable
{
    private readonly GravityTestDb _db = new();

    private async Task<List<AuthorOptionDto>> Search(string name, int limit = 20)
    {
        using var ctx = _db.CreateContext();
        var result = await new AuthorsApiController(ctx).Search(name, limit);
        var ok = Assert.IsType<OkObjectResult>(result.Result);
        return Assert.IsAssignableFrom<IEnumerable<AuthorOptionDto>>(ok.Value).ToList();
    }

    [Fact]
    public async Task Search_ReturnsMatchingAuthors_IgnoringCase_Sorted()
    {
        var list = await Search("tolkien");
        Assert.Equal(new[] { "Christopher Tolkien", "J.R.R. Tolkien" }, list.Select(a => a.Name));
    }

    [Theory]
    [InlineData("lem", 1)]
    [InlineData("tolkien", 2)]
    [InlineData("xyz", 0)]
    public async Task Search_ReturnsExpectedCount(string name, int expected) =>
        Assert.Equal(expected, (await Search(name)).Count);

    [Fact]
    public async Task Search_RespectsLimit_AndSkipsNullNames()
    {
        var list = await Search("tolkien", limit: 1);
        Assert.Single(list);
        Assert.DoesNotContain(list, a => a.Id == 4);
    }
    
    [Fact]
    public async Task Search_EscapesLikeWildcards_PercentAndUnderscore()
    {
        using (var seedCtx = _db.CreateContext())
        {
            seedCtx.Authors.AddRange(
                new LabApp.Areas.Gravity.Models.Author { AuthorId = 10, AuthorName = "100% Autor" },
                new LabApp.Areas.Gravity.Models.Author { AuthorId = 11, AuthorName = "1000 Autor" },
                new LabApp.Areas.Gravity.Models.Author { AuthorId = 12, AuthorName = "Jan_Kowalski" },
                new LabApp.Areas.Gravity.Models.Author { AuthorId = 13, AuthorName = "JanXKowalski" });
            seedCtx.SaveChanges();
        }

        var percentResults = await Search("100%");
        Assert.Equal(new[] { "100% Autor" }, percentResults.Select(a => a.Name));

        var underscoreResults = await Search("jan_k");
        Assert.Equal(new[] { "Jan_Kowalski" }, underscoreResults.Select(a => a.Name));
    }

    public void Dispose() => _db.Dispose();
}