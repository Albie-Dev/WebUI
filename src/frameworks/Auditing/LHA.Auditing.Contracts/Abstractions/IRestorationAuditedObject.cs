namespace LHA.Auditing;

/// <summary>
/// Stores restoration audit information: who restored the entity and when.
/// </summary>
public interface IRestorationAuditedObject : IHasRestorationTime
{
    /// <summary>Identifier of the user who most recently restored this entity.</summary>
    Guid? RestorerId { get; }
}
