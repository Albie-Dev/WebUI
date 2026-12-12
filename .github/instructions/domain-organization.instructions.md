---
applyTo: "**/*.cs"
description: "Use when defining or organizing domain and persistence types, including entities and domain services."
---

# Domain naming and organization

- Apply these rules consistently to every module and service `*.Domain` project. A domain definition belongs under its business feature folder, regardless of whether it is an entity, repository, domain service, event, or value object.
- Name domain and persistence entity CLR types with the `Entity` suffix (for example, `CustomerEntity`).
- Put each entity type in a correspondingly named file (for example, `CustomerEntity.cs`). Keep separate entity types in separate files.
- Organize domain code by its business feature or aggregate (for example, `Users/` or `Tenants/`) instead of placing feature-specific definitions at the domain project root.
- Place entities in the feature's `Entities/` folder and implementations of `DomainService` in that feature's `Services/` folder. For example, `Users/Entities/IdentityUserEntity.cs` and `Users/Services/IdentityUserManager.cs`.
- Keep other feature-specific definitions in responsibility folders such as `ValueObjects/`, `DomainEvents/`, and `Repositories/`; colocate each definition with its corresponding feature.
- Do not leave feature-specific definitions at a domain project's root. Root-level files are reserved for project files, global usings, or genuinely cross-feature abstractions that have no single owning feature.
- Keep genuinely shared domain primitives and abstractions in the appropriate shared or framework project rather than forcing them into a feature folder.
- Update constructors, usages, mappings, tests, and generated EF Core model snapshots when renaming an entity.
- Preserve explicit database table and column names when changing only a CLR type or source filename; change the schema only when explicitly required.
- Do not add the suffix to DTOs, contracts, domain events, value objects, repositories, or EF Core configuration types unless they are themselves entities. Remove a misleading `Entity` suffix from a type that is not an entity.
