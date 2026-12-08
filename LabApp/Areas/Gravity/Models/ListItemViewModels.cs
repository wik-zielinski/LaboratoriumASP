namespace LabApp.Areas.Gravity.Models;

public record AuthorListItem(int AuthorId, string? AuthorName, int BookCount);
public record PublisherListItem(int PublisherId, string? PublisherName, int BookCount);