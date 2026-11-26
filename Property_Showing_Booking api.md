# Property Showing Booking Management API

## 1\. Technology Stack

* C# / ASP.NET Core Web API (.NET 8)
* Entity Framework Core 8
* SQL-Server database
* Clean Architecture
* SOLID principles
* Dependency Injection
* Asynchronous programming
* OpenAPI
* xUnit for automated testing
* Serilog for structured logging

## 2\. Functional Requirements

### Slot Management

* Create property showing slots.
* Each slot must contain:

  * `PropertyId`
  * `StartsAt`
  * `DurationMinutes` (15--120)
  * `Capacity` (1--20)
* `StartsAt` must be in the future.
* Retrieve slots using `propertyId`, `from`, `to`, `page` and
`pageSize` filters.
* Sort results by start time in ascending order.
* Return remaining seats for each slot.
* Maximum `pageSize` must be 100.

### Booking Management

* Allow renters to book available showing slots.
* Booking request must contain `renterEmail` and `partySize` (1--6).
* Initial booking status must be `Confirmed`.
* Prevent duplicate active bookings by the same renter for the same
slot.
* Prevent overbooking.
* Cancelled bookings must release their reserved seats.
* Handle simultaneous booking requests safely, especially when
multiple renters attempt to book the last available seats.

### Booking Status Transitions

Implement the following rules:

* **Confirmed → Cancelled**

  * Allowed for owner or renter.
  * Only before the slot starts.
* **Confirmed → Attended**

  * Allowed only for owner.
  * Only after the slot starts.
* **Confirmed → NoShow**

  * Allowed only for owner.
  * Only after the slot starts.
* `Cancelled`, `Attended` and `NoShow` are final states.
* Reject all invalid transitions with HTTP 409.

Maintain complete booking history containing:

* `BookingId`
* `PreviousStatus`
* `NewStatus`
* `Actor` (`owner` / `renter`)
* `Reason`
* `ChangedAt` timestamp

## 3\. Required REST API Endpoints

Method   Endpoint                       Description

\---

POST     `/slots`                       Create a showing slot
GET      `/slots`                       Get filtered and paginated slots
POST     `/slots/{id}/bookings`         Create a booking
POST     `/bookings/{id}/transitions`   Change booking status
GET      `/bookings/{id}/history`       Retrieve booking history

Use appropriate HTTP status codes:

* **200**: Successful GET
* **201**: Successful creation
* **400**: Invalid input or validation failure
* **404**: Resource not found
* **409**: Business rule violation or booking conflict

Return consistent, meaningful JSON error responses using
`ProblemDetails`.

## 4\. Architecture and Folder Structure

Follow Clean Architecture with separate projects:

* `PropertyBooking.API`
* `PropertyBooking.Application`
* `PropertyBooking.Domain`
* `PropertyBooking.Infrastructure`
* `PropertyBooking.UnitTests`
* `PropertyBooking.IntegrationTests`

Keep responsibilities separate:

**Domain** - Entities - Enums - Business rules - Domain exceptions

**Application** - DTOs - Interfaces - Services / Use cases -
Validators - Business logic

**Infrastructure** - EF Core DbContext - SQL-Server configuration - Entity
configurations - Repository implementations - Concurrency management

**API** - Controllers - Middleware - Dependency injection
configuration - Swagger configuration - Logging configuration

## 5\. Database Design

Create the following entities:

1. `ShowingSlot`
2. `Booking`
3. `BookingHistory`

Configure primary keys, foreign keys, relationships, indexes and
appropriate constraints.

Use SQL-SERVER with EF Core for persistent storage.

Ensure booking operations are concurrency-safe. Use appropriate SQL-Server
transaction and locking strategies, or another reliable approach
compatible with the selected persistence provider. Do not rely on an
in-memory `SemaphoreSlim` as the only protection against overbooking.

## 6\. Validation and Exception Handling

* Implement request validation.
* Keep business validation separate from controller logic.
* Use centralized exception handling middleware.
* Return meaningful validation and conflict messages.
* Use structured logging for important operations and exceptions.
* Avoid exposing internal exception details in API responses.

## 7\. Automated Testing

Write automated tests using xUnit.

**Unit tests:** - Slot validation. - Booking creation. - Party size
validation. - Capacity validation. - Duplicate active booking
prevention. - Booking cancellation. - Cancellation seat release. -
Owner/renter authorization rules. - Attended and NoShow transition
rules. - Final-state transition prevention.

**Integration tests:** - Create slot endpoint. - Retrieve slots
endpoint. - Create booking endpoint. - Booking history endpoint. -
Invalid request handling. - HTTP 404 and 409 responses. - Concurrent
booking attempts for the last available seats.

Tests must be independent, repeatable and use isolated test databases.

## 8\. openai Documentation

Configure Swagger with:

* API descriptions.
* Request and response schemas.
* HTTP response codes.
* Example request payloads.
* Meaningful endpoint descriptions.

## 9\. README Documentation

Create a complete README containing:

* Project overview.
* Technology stack.
* Architecture and folder structure.
* Database design.
* Main business rules.
* How to configure and run the application.
* How to execute database migrations.
* How to run unit and integration tests.
* Swagger URL.
* Sample API requests and responses.
* Concurrency handling approach.
* Main design decisions.
* Improvements possible with more development time.
* AI use disclosure explaining how AI helped, what was changed or
rejected, and any incorrect suggestions.

## 10\. Development Approach

Implement the project step by step.

**Step 1:** Explain the architecture, database design and folder
structure.

**Step 2:** Create the solution and configure project references and
NuGet packages.

**Step 3:** Implement Domain entities, enums and business rules.

**Step 4:** Implement EF Core SQL-Server, database configurations and
repositories.

**Step 5:** Implement Application services, interfaces, DTOs and
validation.

**Step 6:** Implement API controllers, middleware, logging and Swagger.

**Step 7:** Implement unit and integration tests.

**Step 8:** Create README with setup and execution instructions.

**Step 9:** Build the complete solution, fix compilation errors and
execute all automated tests.

## 11\. Important Instructions

* Prioritize correctness, readability and maintainability over
unnecessary complexity.
* Follow SOLID and Clean Architecture principles.
* Avoid putting business logic inside controllers.
* Use `async` / `await` consistently.
* Ensure concurrent bookings cannot exceed slot capacity.
* Do not silently ignore any business requirement.
* Do not claim that tests pass unless they have actually been executed
successfully.
* Keep the implementation appropriate for a three-hour backend
engineering take-home assignment.
* If any feature is incomplete, explicitly document it in README.

## Expected Deliverable

A complete, buildable .NET 8 solution with working REST APIs, SQL-Server
persistence, concurrency-safe booking operations, automated tests,
Swagger documentation and README, ready to push to a Git repository or
submit as a ZIP file.

