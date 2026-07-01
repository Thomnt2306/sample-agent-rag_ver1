## ADDED Requirements

### Requirement: User account creation and management
dms-engine SHALL provide API endpoints for `SystemAdmin` to create, read, update, and deactivate user accounts. Each user has a unique email, display name, hashed password, and one or more roles (`SystemAdmin`, `DocumentManager`, `Viewer`).

#### Scenario: Admin creates a new user
- **WHEN** `SystemAdmin` sends `POST /api/users` with `{email, displayName, password, roles[]}`
- **THEN** system creates the account, assigns roles, returns `201` with `{id, email, displayName, roles[]}`

#### Scenario: Admin lists all users
- **WHEN** `SystemAdmin` sends `GET /api/users`
- **THEN** system returns paginated list of all users with their roles

#### Scenario: Admin updates user roles
- **WHEN** `SystemAdmin` sends `PUT /api/users/{id}/roles` with `{roles[]}`
- **THEN** system updates roles, returns `200` with updated user

#### Scenario: Admin deactivates a user
- **WHEN** `SystemAdmin` sends `DELETE /api/users/{id}`
- **THEN** system marks user as inactive (soft delete), returns `204`; user can no longer login

#### Scenario: Non-admin attempts user management
- **WHEN** a user without `SystemAdmin` role calls any `/api/users/*` endpoint
- **THEN** system returns `403 Forbidden`

### Requirement: Default admin seed on first startup
dms-engine SHALL create a default `SystemAdmin` account (`admin` / `Admin@123`) on first startup when the users table is empty, to allow initial access.

#### Scenario: First startup with empty database
- **WHEN** dms-engine starts and `AspNetUsers` table is empty
- **THEN** system creates user with `UserName=admin`, `Email=admin@dms.local`, role `SystemAdmin`

#### Scenario: Subsequent startups
- **WHEN** dms-engine starts and `AspNetUsers` table already has entries
- **THEN** system does NOT create seed user again
