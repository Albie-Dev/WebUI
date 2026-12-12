namespace LHA.Auditing;

/// <summary>
/// Adds a restoration timestamp to an entity that supports restoration.
/// </summary>
public interface IHasRestorationTime : ISoftDelete
{
    /// <summary>UTC instant when the entity was most recently restored.</summary>
    DateTimeOffset? RestorationTime { get; }
}
