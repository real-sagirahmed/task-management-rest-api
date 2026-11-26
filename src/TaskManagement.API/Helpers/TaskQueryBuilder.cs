using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using TaskManagement.API.DTOs.Common;
using TaskManagement.API.DTOs.Tasks;
using TaskManagement.API.Enums;
using TaskManagement.API.Models;

namespace TaskManagement.API.Helpers;

internal static class TaskQueryBuilder
{
    public static IQueryable<TaskItem> ApplyFilters(
        IQueryable<TaskItem> query,
        TaskItemStatus? status,
        TaskPriority? priority,
        string? search)
    {
        if (status.HasValue)
        {
            query = query.Where(t => t.Status == status.Value);
        }

        if (priority.HasValue)
        {
            query = query.Where(t => t.Priority == priority.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(t =>
                t.Title.ToLower().Contains(term) ||
                (t.Description != null && t.Description.ToLower().Contains(term)));
        }

        return query;
    }

    public static IQueryable<TaskItem> ApplySorting(
        IQueryable<TaskItem> query,
        string sortBy,
        string sortOrder)
    {
        var isDescending = string.Equals(sortOrder, "desc", StringComparison.OrdinalIgnoreCase);

        return (sortBy.ToLowerInvariant(), isDescending) switch
        {
            ("duedate", false) => query.OrderBy(t => t.DueDate == null).ThenBy(t => t.DueDate).ThenBy(t => t.Id),
            ("duedate", true) => query.OrderBy(t => t.DueDate == null).ThenByDescending(t => t.DueDate).ThenByDescending(t => t.Id),
            ("priority", false) => query.OrderBy(t => t.Priority).ThenByDescending(t => t.CreatedAt).ThenBy(t => t.Id),
            ("priority", true) => query.OrderByDescending(t => t.Priority).ThenByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id),
            ("title", false) => query.OrderBy(t => t.Title).ThenBy(t => t.Id),
            ("title", true) => query.OrderByDescending(t => t.Title).ThenByDescending(t => t.Id),
            (_, false) => query.OrderBy(t => t.CreatedAt).ThenBy(t => t.Id),
            (_, true) => query.OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id)
        };
    }

    public static async Task<PagedResponse<TResult>> ToPagedResponseAsync<TSource, TResult>(
        IQueryable<TSource> query,
        int pageNumber,
        int pageSize,
        Expression<Func<TSource, TResult>> selector,
        CancellationToken cancellationToken)
    {
        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);

        var items = totalCount == 0
            ? []
            : await query
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(selector)
                .ToListAsync(cancellationToken);

        return new PagedResponse<TResult>(items, pageNumber, pageSize, totalCount, totalPages);
    }
}
