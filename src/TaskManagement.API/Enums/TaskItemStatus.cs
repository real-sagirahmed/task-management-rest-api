namespace TaskManagement.API.Enums;

// ARCHITECTURAL INTENT: Named TaskItemStatus instead of TaskStatus to prevent compiler ambiguities
// with System.Threading.Tasks.TaskStatus across async methods while keeping JSON payloads as "status".
public enum TaskItemStatus
{
    Pending = 1,
    InProgress = 2,
    Completed = 3,
    Cancelled = 4
}
