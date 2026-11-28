namespace SQMS.Models;

public enum UserRole
{
    Student,
    Staff,
    Admin
}

/// <summary>The five lifecycle states of a query (Assignment 3, section 4).</summary>
public enum QueryStatus
{
    Submitted,
    Assigned,
    InProgress,
    Resolved,
    Closed
}

public enum QueryPriority
{
    Low,
    Medium,
    High
}
