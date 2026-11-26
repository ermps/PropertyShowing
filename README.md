# Property Showing Booking Management API

A Clean Architecture .NET 8 Web API for managing property showing slots, concurrency-safe renter bookings, and auditable booking status transitions backed by SQL Server and Entity Framework Core.

---

## 1. Project Overview

The Property Showing Booking Management API enables property owners and renters to:
- Schedule property showing slots with configurable start times, durations, and seat capacities.
- Query and paginate available showing slots with real-time remaining seat counts.
- Book seats in showing slots safely under concurrent load without overbooking or duplicate active bookings.
- Transition bookings through a strict lifecycle (`Confirmed` → `Cancelled` / `Attended` / `NoShow`) with actor and timing enforcement.
- Inspect the complete, immutable audit history of every booking.

---

## 2. Technology Stack

- **Runtime & Framework:** .NET 8 / ASP.NET Core Web API
- **ORM & Database:** Entity Framework Core 8 + SQL Server (LocalDB / SQL Server)
- **Architecture:** Clean Architecture, SOLID principles, Dependency Injection
- **Validation:** FluentValidation + Domain invariants
- **Logging:** Serilog (`Serilog.AspNetCore`) structured logging
- **API Documentation:** Swashbuckle / OpenAPI (Swagger UI) with XML comments and payload examples
- **Testing:** xUnit, NSubstitute, `Microsoft.AspNetCore.Mvc.Testing`

---

## 3. Architecture and Folder Structure

```text
PropertyBooking.sln
├── src/
│   ├── PropertyBooking.Domain/           # Entities, enums, domain exceptions, core business rules
│   │   ├── Entities/                     # ShowingSlot, Booking, BookingHistory
│   │   ├── Enums/                        # BookingStatus, BookingActor
│   │   └── Exceptions/                   # DomainValidationException, DomainConflictException, EntityNotFoundException
│   ├── PropertyBooking.Application/      # Use cases, DTOs, interfaces, FluentValidation validators
│   │   ├── DTOs/                         # Request/response records & PagedResponse<T>
│   │   ├── Interfaces/                   # Repository, UnitOfWork, IDateTimeProvider, service interfaces
│   │   ├── Services/                     # ShowingSlotService, BookingService
│   │   └── Validators/                   # CreateSlotRequestValidator, GetSlotsQueryValidator, etc.
│   ├── PropertyBooking.Infrastructure/   # EF Core DbContext, SQL Server configs, migrations, repositories
│   │   ├── Persistence/                  # PropertyBookingDbContext, EntityTypeConfigurations, Migrations
│   │   ├── Repositories/                 # ShowingSlotRepository, BookingRepository, BookingHistoryRepository, UnitOfWork
│   │   └── Services/                     # SystemDateTimeProvider
│   └── PropertyBooking.API/              # Controllers, middleware, Swagger, Serilog, DI composition
│       ├── Controllers/                  # SlotsController, BookingsController
│       ├── Middleware/                   # ExceptionHandlingMiddleware (RFC 9110 ProblemDetails)
│       └── Swagger/                      # ExampleSchemaFilter
└── tests/
    ├── PropertyBooking.UnitTests/        # Domain & Application unit tests
    └── PropertyBooking.IntegrationTests/ # End-to-end API & SQL Server concurrency tests
```

---

## 4. Database Design

Three tables managed via EF Core 8 migrations:

1. **`ShowingSlots`**
   - `Id` (`uniqueidentifier`, PK)
   - `PropertyId` (`uniqueidentifier`, required)
   - `StartsAt` (`datetimeoffset`, required)
   - `DurationMinutes` (`int`, check constraint `15..120`)
   - `Capacity` (`int`, check constraint `1..20`)
   - `CreatedAt` (`datetimeoffset`, required)
   - Indexes: `(PropertyId, StartsAt)`, `(StartsAt)`

2. **`Bookings`**
   - `Id` (`uniqueidentifier`, PK)
   - `ShowingSlotId` (`uniqueidentifier`, FK → `ShowingSlots.Id` cascade delete)
   - `RenterEmail` (`nvarchar(256)`, required, normalized lowercase)
   - `PartySize` (`int`, check constraint `1..6`)
   - `Status` (`int`, enum `BookingStatus`)
   - `CreatedAt`, `UpdatedAt` (`datetimeoffset`, required)
   - Filtered unique index: `(ShowingSlotId, RenterEmail) WHERE [Status] = 1` (`Confirmed`) to enforce one active booking per renter per slot at the database level.

3. **`BookingHistories`**
   - `Id` (`uniqueidentifier`, PK)
   - `BookingId` (`uniqueidentifier`, FK → `Bookings.Id` cascade delete)
   - `PreviousStatus` (`int`, nullable; `null` on initial creation)
   - `NewStatus` (`int`, required)
   - `Actor` (`int`, enum `BookingActor`)
   - `Reason` (`nvarchar(500)`, nullable)
   - `ChangedAt` (`datetimeoffset`, required)
   - Index: `(BookingId, ChangedAt)`

---

## 5. Main Business Rules

- **Showing Slots:**
  - `StartsAt` must be in the future.
  - `DurationMinutes` must be `15–120`; `Capacity` must be `1–20`.
  - `GET /slots` supports `propertyId`, `from`, `to`, `page`, and `pageSize` (max `100`), sorted by `StartsAt` ascending, returning `remainingSeats`.
- **Bookings:**
  - `partySize` must be `1–6`; initial status is `Confirmed`.
  - Duplicate active (`Confirmed`) bookings by the same renter email for the same slot are rejected with `409 Conflict`.
  - Overbooking beyond remaining seats is rejected with `409 Conflict`.
  - Cancelled bookings release their reserved seats.
- **Status Transitions:**
  - `Confirmed → Cancelled`: allowed for `Owner` or `Renter`, only **before** `StartsAt`.
  - `Confirmed → Attended`: allowed only for `Owner`, only **after** `StartsAt`.
  - `Confirmed → NoShow`: allowed only for `Owner`, only **after** `StartsAt`.
  - `Cancelled`, `Attended`, and `NoShow` are final states; any further transition returns `409 Conflict`.

---

## 6. How to Configure and Run the Application

1. Ensure **.NET 8 SDK** and **SQL Server / SQL Server LocalDB** are installed.
2. Update the connection string in `src/PropertyBooking.API/appsettings.json` if not using LocalDB:
   ```json
   "ConnectionStrings": {
     "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=PropertyBookingDb;Trusted_Connection=True;MultipleActiveResultSets=true"
   }
   ```
3. Apply database migrations (see Section 7).
4. Run the API:
   ```bash
   dotnet run --project src/PropertyBooking.API
   ```

---

## 7. How to Execute Database Migrations

Apply the existing `InitialCreate` migration to your configured SQL Server database:

```bash
dotnet ef database update --project src/PropertyBooking.Infrastructure --startup-project src/PropertyBooking.API
```

---

## 8. How to Run Unit and Integration Tests

Run all unit and integration tests (integration tests automatically provision and tear down isolated LocalDB databases per test run):

```bash
dotnet test
```

Run projects individually:
```bash
dotnet test tests/PropertyBooking.UnitTests
dotnet test tests/PropertyBooking.IntegrationTests
```

---

## 9. Swagger URL

When running in the `Development` environment, Swagger UI is available at:

- `https://localhost:<port>/swagger` (or `http://localhost:<port>/swagger`)

---

## 10. Sample API Requests and Responses

### Create a Showing Slot (`POST /slots`)
Request:
```json
{
  "propertyId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "startsAt": "2026-12-05T14:00:00Z",
  "durationMinutes": 45,
  "capacity": 5
}
```
Response (`201 Created`):
```json
{
  "id": "a1b2c3d4-0000-0000-0000-000000000001",
  "propertyId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "startsAt": "2026-12-05T14:00:00+00:00",
  "durationMinutes": 45,
  "capacity": 5,
  "remainingSeats": 5,
  "createdAt": "2026-11-26T15:30:00+00:00"
}
```

### Create a Booking (`POST /slots/{id}/bookings`)
Request:
```json
{
  "renterEmail": "alex.morgan@example.com",
  "partySize": 2
}
```
Response (`201 Created`):
```json
{
  "id": "b1b2c3d4-0000-0000-0000-000000000002",
  "showingSlotId": "a1b2c3d4-0000-0000-0000-000000000001",
  "renterEmail": "alex.morgan@example.com",
  "partySize": 2,
  "status": "Confirmed",
  "createdAt": "2026-11-26T15:31:00+00:00",
  "updatedAt": "2026-11-26T15:31:00+00:00"
}
```

### Transition Booking Status (`POST /bookings/{id}/transitions`)
Request:
```json
{
  "targetStatus": "Cancelled",
  "actor": "Renter",
  "reason": "Schedule conflict"
}
```

### Retrieve Booking History (`GET /bookings/{id}/history`)
Response (`200 OK`):
```json
[
  {
    "id": "c1b2c3d4-0000-0000-0000-000000000003",
    "bookingId": "b1b2c3d4-0000-0000-0000-000000000002",
    "previousStatus": null,
    "newStatus": "Confirmed",
    "actor": "Renter",
    "reason": "Booking created",
    "changedAt": "2026-11-26T15:31:00+00:00"
  },
  {
    "id": "c1b2c3d4-0000-0000-0000-000000000004",
    "bookingId": "b1b2c3d4-0000-0000-0000-000000000002",
    "previousStatus": "Confirmed",
    "newStatus": "Cancelled",
    "actor": "Renter",
    "reason": "Schedule conflict",
    "changedAt": "2026-11-26T15:32:00+00:00"
  }
]
```

---

## 11. Concurrency Handling Approach

Concurrent booking requests for the same showing slot are serialized at the SQL Server level without in-memory locks:
1. `UnitOfWork.ExecuteInTransactionAsync` opens a database transaction (wrapped in EF Core's execution strategy).
2. `ShowingSlotRepository.GetByIdWithBookingsForUpdateAsync` executes:
   ```sql
   SELECT * FROM ShowingSlots WITH (UPDLOCK, ROWLOCK) WHERE Id = @slotId
   ```
   This acquires a row-level update lock on the target `ShowingSlots` row, serializing concurrent booking attempts for that specific slot while leaving other slots unblocked and avoiding `Serializable` range-lock deadlocks.
3. Bookings for that slot are loaded inside the locked transaction, remaining seats and duplicate active booking rules are evaluated in `ShowingSlot.AddBooking`, and the new booking is persisted before committing.
4. A SQL Server filtered unique index on `Bookings (ShowingSlotId, RenterEmail) WHERE [Status] = 1` provides an additional database-level safeguard against duplicate active bookings.

---

## 12. Main Design Decisions

- **Rich Domain Model:** Business invariants (seat calculation, duplicate active booking checks, transition state machine, actor/timing rules) live inside `ShowingSlot` and `Booking` rather than controllers or anemic services.
- **Explicit `IDateTimeProvider`:** Decouples time-sensitive rules (`StartsAt > UtcNow`, before/after slot start transitions) from `DateTimeOffset.UtcNow`, enabling deterministic unit and integration tests.
- **RFC 9110 `ProblemDetails`:** Centralized `ExceptionHandlingMiddleware` translates FluentValidation, domain validation, not-found, and conflict exceptions into consistent `ProblemDetails` / `ValidationProblemDetails` responses without leaking internal exception details.
- **String-serialized Enums:** `JsonStringEnumConverter` is configured so API payloads and Swagger schemas use readable enum names (`Confirmed`, `Cancelled`, `Owner`, `Renter`).

---

## 13. Possible Improvements with More Development Time

- Add authentication and authorization (e.g., JWT / policy-based auth) so `Owner` and `Renter` identities are derived from verified claims rather than request payload fields.
- Add overlapping-slot prevention per property (optional business rule depending on whether a property can host parallel showings).
- Add cursor-based pagination and `ETag` / `If-Match` optimistic concurrency headers on booking transitions.
- Add Docker / Testcontainers setup in CI so integration tests run identically on Linux/macOS agents without LocalDB.

---

## 14. AI Use Disclosure

AI assistance was used to scaffold the Clean Architecture solution, generate initial entity/repository/controller boilerplate, write unit and integration test cases, and draft documentation.
- **What was reviewed and refined:** During integration test execution, the Serilog request logging middleware (`UseSerilogRequestLogging`) was initially placed after `ExceptionHandlingMiddleware`, causing validation failures (`400`) to be logged as `500` by Serilog before the exception middleware handled them; the middleware order in `Program.cs` was corrected and re-verified.
- **Verification:** All compilation, EF Core migration generation, unit tests, and SQL Server LocalDB integration tests (including concurrent booking stress tests) were executed directly against the final codebase.
