---
applyTo: "**/*DbContextFactory.cs"
description: "Use when creating or changing EF Core design-time DbContext factories and migrator configuration."
---

# EF Core design-time configuration

- Never hardcode connection strings or credentials in an `IDesignTimeDbContextFactory`.
- Load the connection string from the `appsettings` configuration of the migrator project that owns the corresponding database/context. Do not rely on the startup project or EF CLI working directory to select configuration implicitly.
- Use the shared `MigratorConfiguration` helper when available. If a new project cannot reference it, follow the same explicit configuration path and precedence: migrator `appsettings.json`, optional environment-specific settings, then environment variables.
- Use the connection-string key configured for that migrator and database provider; fail with a clear error if it is missing. Never silently fall back to a sample or default connection string.
- Keep provider-specific EF options in the factory, while keeping configuration loading behavior reusable and consistent across factories.
- When adding a new context or migrator, add or update its factory to point to that exact migrator project and verify `dotnet ef` resolves the intended context and migrations.
