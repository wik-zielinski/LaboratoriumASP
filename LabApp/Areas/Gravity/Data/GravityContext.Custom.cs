using LabApp.Areas.Gravity.Models;
using Microsoft.EntityFrameworkCore;

namespace LabApp.Areas.Gravity.Data;

public partial class GravityContext
{
    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Book>().Property(e => e.BookId).ValueGeneratedOnAdd();
        modelBuilder.Entity<Author>().Property(e => e.AuthorId).ValueGeneratedOnAdd();
        modelBuilder.Entity<Publisher>().Property(e => e.PublisherId).ValueGeneratedOnAdd();
        modelBuilder.Entity<BookLanguage>().Property(e => e.LanguageId).ValueGeneratedOnAdd();
    }
}