using System.ComponentModel.DataAnnotations;
using LabApp.Models;

namespace LabApp.Tests;

public class ValidationTests
{
    // Test #7* (dodatkowy – walidacja ISBN z Lab 2 z włączoną sumą kontrolną)
    [Theory]
    [InlineData("978-83-08-06534-1", true)]  // poprawny ISBN-13 (Solaris)
    [InlineData("9780306406157", true)]      // poprawny ISBN-13 bez myślników
    [InlineData("9780306406158", false)]     // błędna suma kontrolna ISBN-13
    [InlineData("0-306-40615-2", true)]      // poprawny ISBN-10
    [InlineData("0-8044-2957-X", true)]      // poprawny ISBN-10 z 'X'
    [InlineData("12345", false)]             // zła długość
    [InlineData("978-83-08-06534-A", false)] // niedozwolony znak
    public void IsbnAttribute_WithChecksum_Validates(string isbn, bool expectedValid)
    {
        var attr = new IsbnAttribute(requireCheckSum: true);
        var result = attr.GetValidationResult(isbn, new ValidationContext(new object()));
        Assert.Equal(expectedValid, result == ValidationResult.Success);
    }

    // Zadanie E2 – walidacja atrybutów parametru bez uruchamiania potoku MVC
    [Fact]
    public void MinLengthAttribute_ValidatorRejectsTooShortValue()
    {
        var results = new List<ValidationResult>();
        var isValid = Validator.TryValidateValue(
            "h",
            new ValidationContext("h"),
            results,
            new[] { new MinLengthAttribute(2) });

        Assert.False(isValid);
        Assert.Single(results);
    }
}