using System.ComponentModel.DataAnnotations;
using LabApp.Areas.Gravity.Data;
using LabApp.Areas.Gravity.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LabApp.Areas.Gravity.Controllers.Api;

[ApiController]                                          // automatyczna walidacja parametrów (400) i ProblemDetails
[Route("api/gravity/publishers")]                        // routing atrybutowy – kontroler API nie potrzebuje [Area]
[Authorize]                                              // Lab 6: dane Gravity tylko dla zalogowanych
[Produces("application/json")]
public class PublishersApiController : ControllerBase    // ControllerBase – API nie potrzebuje widoków
{
    private readonly GravityContext _db;
    public PublishersApiController(GravityContext db) => _db = db;

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<PublisherOptionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IEnumerable<PublisherOptionDto>>> Search(
        [FromQuery, Required, MinLength(2), MaxLength(100)] string name,
        [FromQuery, Range(1, 50)] int limit = 20,
        CancellationToken ct = default)                  // przerwane żądanie (np. kolejne naciśnięcie klawisza) przerywa zapytanie SQL
    {
        var escaped = name.Trim()
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_");
        var pattern = $"%{escaped}%";

        var items = await _db.Publishers
            .AsNoTracking()
            .Where(p => p.PublisherName != null && EF.Functions.Like(p.PublisherName, pattern, "\\"))
            .OrderBy(p => p.PublisherName)
            .Take(limit)
            .Select(p => new PublisherOptionDto(p.PublisherId, p.PublisherName!))
            .ToListAsync(ct);

        return Ok(items);
    }
    
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(PublisherDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PublisherDetailsDto>> GetById(int id, CancellationToken ct = default)
    {
        var publisher = await _db.Publishers
            .AsNoTracking()
            .Where(p => p.PublisherId == id)
            .Select(p => new PublisherDetailsDto(p.PublisherId, p.PublisherName ?? "", p.Books.Count))
            .FirstOrDefaultAsync(ct);

        return publisher is null ? NotFound() : Ok(publisher);
    }

    [HttpPost]
    [Authorize(Policy = "GravityWrite")]
    [IgnoreAntiforgeryToken]
    [ProducesResponseType(typeof(PublisherDetailsDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PublisherDetailsDto>> Create(
        [FromBody] CreatePublisherDto dto,
        CancellationToken ct = default)
    {
        var trimmed = dto.Name.Trim();
        var exists = await _db.Publishers
            .AnyAsync(p => p.PublisherName != null && p.PublisherName.ToLower() == trimmed.ToLower(), ct);

        if (exists)
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Wydawca o podanej nazwie już istnieje."
            });

        var entity = new Publisher { PublisherName = trimmed };
        _db.Publishers.Add(entity);
        await _db.SaveChangesAsync(ct);

        var created = new PublisherDetailsDto(entity.PublisherId, entity.PublisherName!, 0);
        return CreatedAtAction(nameof(GetById), new { id = entity.PublisherId }, created);
    }
}

public record PublisherOptionDto(int Id, string Name);

public record PublisherDetailsDto(int Id, string Name, int BookCount);

public record CreatePublisherDto(
    [property: Required, StringLength(400, MinimumLength = 2)] string Name);