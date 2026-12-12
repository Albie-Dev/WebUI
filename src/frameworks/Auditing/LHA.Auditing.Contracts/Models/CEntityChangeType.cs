namespace LHA.Auditing;

/// <summary>
/// Type of entity change tracked in audit logs.
/// </summary>
public enum CEntityChangeType : byte
{
    /// <summary>
    /// 0 - Created: A new entity was created.
    /// </summary>
    Created = 0,

    /// <summary>
    /// 1 - Updated: An existing entity was modified.
    /// </summary>
    Updated = 1,

    /// <summary>
    /// 2 - Deleted: An entity was soft-deleted.
    /// </summary>
    Deleted = 2,

    /// <summary>
    /// 3 - HardDeleted: An entity was physically removed from storage.
    /// </summary>
    HardDeleted = 3,

    /// <summary>
    /// 4 - Restored: A soft-deleted entity was restored.
    /// </summary>
    Restored = 4
}
