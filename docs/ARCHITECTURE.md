# ELVORYSA architecture

- API is the only layer that will access PostgreSQL. Domain contains entities, Application contains MediatR queries and validation, Persistence implements EF Core and catalog queries. Infrastructure is reserved for external service adapters.
- Web is the host; Web.Client contains all migrated routes and interactive components. Interactive Auto and prerendering are enabled globally at Routes and HeadOutlet. Both hosts register identical demo state and API clients. Public health result is persisted across prerendering; customer/admin state is not.
- Contracts, ApiClient and UI are shared with MAUI. No separate admin app.
- Current API: health, read-only categories, brands and paginated products. Current EF model: 63 business tables, initial PostgreSQL migration, frozen snapshot and four reporting views. See [database guide](DATABASE.md). Migration and runtime validation have not been executed. No production JWT issuance/validation, write APIs or integration with existing mock workflows.
- Existing UI source namespaces and numerous GLOW labels are retained intentionally to minimize migration risk. Rebrand all UI copy and namespaces in a later focused change. Existing demo admin functionality is not finished.
- Core solution excludes mobile to allow standard .NET builds without workloads. Full solution includes 13 projects. Package versions are baseline .NET 10-compatible pins, not a verified latest security patch set. Upgrade compatible patches before production.
- Local database password must be set via user secrets or environment variables. No remote connection to local PostgreSQL has been attempted.
- Next: compile and fix any inherited Razor issues; validate EF mappings, migration and DDL against a disposable PostgreSQL instance; implement secure authentication; migrate catalog and inventory commands/queries; integrate each customer/admin feature via API; then build mobile UI.
