---
applyTo: "**/*.cs"
---

# Timestamp naming

- Name `DateTime` and `DateTimeOffset` properties, including positional record properties, with a semantic `Time` suffix rather than `At` or `AtUtc`.
- Put the UTC qualifier after `Time`, for example `OccurredTimeUtc`.
- Use audit terminology for audit metadata: `CreationTime`, `LastModificationTime`, `DeletionTime`, and `RestorationTime`.
- Apply the convention consistently to domain entities, DTOs, API and event contracts, job contracts, and their mappings.
- When mapping from a third-party contract, keep its member name unchanged and assign it to the correctly named local property.
- If the application has not been deployed and its database is not in use, update or regenerate the initial migration and schema directly; do not add a compatibility migration or preserve obsolete storage names.
- After migrations have been deployed, preserve migration history and add a forward migration that safely renames the database column.
