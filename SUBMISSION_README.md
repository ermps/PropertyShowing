# Submission Overview — Property Showing Booking Management

This document summarizes how to run the solution and its automated tests, the key architectural and concurrency design decisions, what would be improved with more time, and scope completion status.

---

## 1. How to Run the Application and Its Tests

### Prerequisites
- **.NET 8 SDK** (`8.0.x`)
- **SQL Server** or **SQL Server LocalDB** (`(localdb)\mssqllocaldb`)
- **Node.js** (v18+ / v24 tested) and **npm** (for the React UI)

### Apply Database Migrations
```bash
dotnet ef database update --project src/PropertyBooking.Infrastructure --startup-project src/PropertyBooking.API
```

### Run the Backend API (.NET 8)
```bash
dotnet run --project src/PropertyBooking.API --launch-profile http
```
- API base URL: `http://localhost:5155`
- Swagger UI: `http://localhost:5155/swagger`

### Run the React Frontend (`frontend/`)
In a separate terminal:
```bash
cd frontend
npm install
npm run dev -- --port 5173
```
- React UI URL: `http://localhost:5173`
- To point the UI to a different API URL, set `VITE_API_BASE_URL` (defaults to `http://localhost:5155`).

### Run Automated Tests
Run all unit and integration tests:
```bash
dotnet test --configuration Release
```
- **Unit Tests (`tests/PropertyBooking.UnitTests`)**: 36 tests covering domain invariants, state transitions, actor/timing rules, validation, and application services.
- **Integration Tests (`tests/PropertyBooking.IntegrationTests`)**: 7 end-to-end tests using `WebApplicationFactory<Program>` and isolated SQL Server LocalDB databases per test run (including a 10-way concurrent booking test).

Build the React frontend production bundle:
```bash
cd frontend
npm run build
```

---

## 2. Main Design Decisions

1. **Clean Architecture with Rich Domain Entities**
   - `PropertyBooking.Domain` has zero framework dependencies and encapsulates business invariants inside `ShowingSlot` and `Booking` (seat calculation, party size bounds, duplicate active booking prevention, and the status transition state machine).
   - Controllers in `PropertyBooking.API` are thin HTTP adapters delegating to `IShowingSlotService` and `IBookingService`.

2. **Database-Level Concurrency Control (No In-Memory `SemaphoreSlim`)**
   - Booking creation runs inside `UnitOfWork.ExecuteInTransactionAsync` and acquires a SQL Server row-level update lock on the target slot:
     ```sql
     SELECT * FROM ShowingSlots WITH (UPDLOCK, ROWLOCK) WHERE Id = @slotId
     ```
   - This serializes concurrent bookings for the *same* slot without blocking other slots and avoids `Serializable` range-lock deadlocks.
   - A filtered unique index on `Bookings (ShowingSlotId, RenterEmail) WHERE [Status] = 1` (`Confirmed`) provides a second database-level guard against duplicate active bookings.

3. **Deterministic Time Abstraction (`IDateTimeProvider`)**
   - Time-sensitive rules (`StartsAt > UtcNow`, cancellation before slot start, `Attended`/`NoShow` after slot start) depend on `IDateTimeProvider` rather than `DateTimeOffset.UtcNow` directly, enabling deterministic unit and integration tests.

4. **Consistent Error Handling (`ProblemDetails`)**
   - `ExceptionHandlingMiddleware` maps FluentValidation errors (`400`), domain validation errors (`400`), missing resources (`404`), business rule/concurrency conflicts (`409`), and unexpected errors (`500`, without leaking stack traces) to RFC 9110 `ProblemDetails` / `ValidationProblemDetails`.
   - `UseSerilogRequestLogging()` is registered before `ExceptionHandlingMiddleware` so handled `4xx` responses are logged with their actual status codes rather than `500`.

5. **Separate React UI (`frontend/`)**
   - Built with Vite + React in `frontend/` alongside `PropertyBooking.sln`, integrating all 5 REST endpoints with `ProblemDetails` error surfacing and CORS configured on the API.

---

## 3. What Would Be Done With More Time

- **Authentication & Authorization:** Replace the request-provided `actor` (`Owner` / `Renter`) with authenticated JWT claims and property-ownership checks.
- **Overlapping Slot Prevention:** Add configurable per-property schedule conflict detection when creating new showing slots.
- **Optimistic Concurrency on Transitions:** Add `RowVersion` / `ETag` (`If-Match`) checks on `POST /bookings/{id}/transitions` to guard against simultaneous status updates.
- **Frontend Automated Tests & Containerization:** Add Vitest/Playwright tests for the React UI and a `docker-compose.yml` (API + SQL Server + Frontend) for one-command cross-platform startup.

---

## 4. Scope & Skipped Items

All required backend endpoints, SQL Server persistence, concurrency protection, unit/integration tests, Swagger documentation, and the separate React UI were implemented and verified. No required features were skipped.
