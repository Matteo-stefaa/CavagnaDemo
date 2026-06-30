---
name: scaffold-endpoint
description: >
  Scaffold a new Minimal API endpoint group in CavagnaDemo.
  Creates Api/XxxEndpoints.cs following the MapGroup + WithTags + Results<T> pattern
  and registers it in Program.cs. Use when the user asks to:
  add / create / scaffold a new API endpoint or route, create a new Minimal API,
  add REST routes for an entity, add /api/xxx endpoints,
  or says phrases like "crea endpoint", "aggiungi API per", "nuovo endpoint",
  "crea route", "aggiungi un endpoint Minimal API", "scaffold endpoint".
---

# scaffold-endpoint

## Rigidità
Rigid — follow every step exactly. Do not skip verification.

## Step 0 — Collect required information

If any of the following is missing from the user's request, ask with AskUserQuestion before writing any file:

| Info | Example |
|------|---------|
| **EntityName** — PascalCase singular | `Category`, `Supplier`, `Invoice` |
| **routePrefix** — full path under /api/ | `/api/categories` |
| **ServiceName** — existing service class to inject, or `none` | `CategoryService` |
| **Operations** — which HTTP verbs to scaffold | GET list, GET by id, POST, PUT, DELETE, PATCH |

If `ServiceName` is `none`, still generate the file with a `// TODO: inject service` comment and no DI.

Derive obvious defaults without asking:
- `routePrefix` = `/api/{entityName.ToLowerPlural()}` when not stated
- Operations = GET list + GET by id + POST + PUT + DELETE when not stated

---

## Step 1 — Create `Api/{EntityName}Endpoints.cs`

### Rules (from existing endpoints — do not deviate)
- Namespace: `namespace CavagnaDemo.Api;` (file-scoped)
- Usings: `using CavagnaDemo.Models;` and `using CavagnaDemo.Services;`
- Define `record` types for every request body **above** the class declaration
- Class: `public static class {EntityName}Endpoints`
- Extension method signature: `public static void Map{EntityName}Endpoints(this WebApplication app)`
- Group: `var group = app.MapGroup("{routePrefix}").WithTags("{EntityName}s");`
- Inject services directly in handler lambda parameters — **never via constructor**
- Route constraint for int id: `/{id:int}`
- Return values:

| Situation | Return |
|-----------|--------|
| Success (list) | `Results.Ok(dto)` |
| Success (single) | `Results.Ok(entity)` |
| Created | `Results.Created($"{routePrefix}/{id}", entity)` |
| Updated | `Results.NoContent()` |
| Deleted | `Results.NoContent()` |
| Not found | `Results.NotFound()` |
| Invalid input | `Results.BadRequest("message")` |

- Project entity to anonymous DTO in GET handlers (never return raw EF entity with nav props)
- Use `async`/`await` for all service calls

### Template

```csharp
using CavagnaDemo.Models;
using CavagnaDemo.Services;

namespace CavagnaDemo.Api;

public record Create{EntityName}Request(/* fields */);
public record Update{EntityName}Request(/* fields */);

public static class {EntityName}Endpoints
{
    public static void Map{EntityName}Endpoints(this WebApplication app)
    {
        var group = app.MapGroup("{routePrefix}").WithTags("{EntityName}s");

        // GET /
        group.MapGet("/", async ({ServiceName} svc) =>
        {
            var items = await svc.GetAll{EntityName}s();
            var dto = items.Select(x => new { x.Id /*, other fields */ });
            return Results.Ok(dto);
        });

        // GET /{id}
        group.MapGet("/{id:int}", async (int id, {ServiceName} svc) =>
        {
            var item = await svc.GetByIdAsync(id);
            return item is null ? Results.NotFound() : Results.Ok(item);
        });

        // POST /
        group.MapPost("/", async (Create{EntityName}Request req, {ServiceName} svc) =>
        {
            var entity = new {EntityName} { /* map from req */ };
            var created = await svc.Create{EntityName}(entity);
            return Results.Created($"{routePrefix}/{created.Id}", created);
        });

        // PUT /{id}
        group.MapPut("/{id:int}", async (int id, Update{EntityName}Request req, {ServiceName} svc) =>
        {
            var entity = new {EntityName} { Id = id /*, map from req */ };
            var ok = await svc.Update{EntityName}(entity);
            return ok ? Results.NoContent() : Results.NotFound();
        });

        // DELETE /{id}
        group.MapDelete("/{id:int}", async (int id, {ServiceName} svc) =>
        {
            var ok = await svc.Delete{EntityName}(id);
            return ok ? Results.NoContent() : Results.NotFound();
        });
    }
}
```

Generate only the operations the user requested. Remove unused `record` types.
Add `PATCH` or action endpoints (e.g. `/{id}/ship`) as needed by the user's spec.

---

## Step 2 — Register the extension method in `Program.cs`

Find the Minimal API registration block (the three consecutive `app.MapXxxEndpoints();` calls).
Insert after the last one, before `app.MapControllerRoute(...)`:

```csharp
app.Map{EntityName}Endpoints();
```

Use the Edit tool — do NOT rewrite the whole file.

---

## Step 3 — Register service in DI (only if new service)

If a brand-new `{ServiceName}` is being created (doesn't exist yet), add after the last
`builder.Services.AddScoped<...>();` in `Program.cs`:

```csharp
builder.Services.AddScoped<{ServiceName}>();
```

Skip this step if the service already exists in Program.cs.

---

## Step 4 — Verify

Run:
```bash
dotnet build
```

Build must succeed with 0 errors. If it fails, fix the error before reporting completion.

Confirm to the user:
- New file created: `Api/{EntityName}Endpoints.cs`
- Route group: `{routePrefix}` with Swagger tag `{EntityName}s`
- Program.cs updated with registration call
- `dotnet build` passed
