using System.ComponentModel.DataAnnotations;
using TaskManagement.API.DTOs.Tasks;
using TaskManagement.API.Enums;

namespace TaskManagement.Tests.Services;

public class TaskQueryParametersTests
{
    [Fact]
    public void ArchitecturalLocks_MatchLockedSpecificationBounds()
    {
        // Regression locks ensuring spec invariants cannot drift silently.
        Assert.Equal(100, TaskQueryParameters.MaxPageSize);
        Assert.Equal(4, TaskQueryParameters.AllowedSortFields.Count);
        Assert.Equal(["createdAt", "dueDate", "priority", "title"], TaskQueryParameters.AllowedSortFields);
        Assert.Equal(4, Enum.GetValues<TaskItemStatus>().Length);
        Assert.Equal(4, Enum.GetValues<TaskPriority>().Length);
    }

    [Theory]
    [InlineData(0, 10, "createdAt", "desc")]
    [InlineData(1, 0, "createdAt", "desc")]
    [InlineData(1, 101, "createdAt", "desc")]
    [InlineData(1, 10, "unknownField", "desc")]
    [InlineData(1, 10, "createdAt", "sideways")]
    public void Validate_RejectsOutOfBoundsOrDisallowedParameters(
        int pageNumber,
        int pageSize,
        string sortBy,
        string sortOrder)
    {
        var parameters = new TaskQueryParameters
        {
            PageNumber = pageNumber,
            PageSize = pageSize,
            SortBy = sortBy,
            SortOrder = sortOrder
        };

        var results = ValidateModel(parameters);

        Assert.NotEmpty(results);
    }

    [Fact]
    public void Validate_RejectsUndefinedEnumFilterValues()
    {
        var parameters = new TaskQueryParameters
        {
            Status = (TaskItemStatus)99,
            Priority = (TaskPriority)99
        };

        var results = ValidateModel(parameters);

        Assert.Equal(2, results.Count);
    }

    private static List<ValidationResult> ValidateModel(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }
}
