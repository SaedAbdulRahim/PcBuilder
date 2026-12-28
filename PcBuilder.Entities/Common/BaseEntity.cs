namespace PcBuilder.Entities.Common;

/// <summary>
/// Base class for all persisted domain entities, providing identity, audit timestamps, and soft-delete support.
/// </summary>
public abstract class BaseEntity
{
    public int Id { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Stamps the entity with the current UTC modification time.
    /// </summary>
    public void MarkUpdated()
    {
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Marks the entity as inactive (soft delete) and updates its timestamp.
    /// </summary>
    public void SoftDelete()
    {
        IsActive = false;
        MarkUpdated();
    }

    /// <summary>
    /// Restores a previously soft-deleted entity and updates its timestamp.
    /// </summary>
    public void Restore()
    {
        IsActive = true;
        MarkUpdated();
    }
}
