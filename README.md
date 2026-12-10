# Energy Assistance Workflow Validator

A small VB.NET console application that simulates energy assistance application management, validation, workflow transitions, and troubleshooting of inconsistent data. It is a small code sample.


## Features

- **Application management:** create, search, view, and update applications
- **Business logic validation:** missing fields, invalid income/household values, status checks, and verification consistency
- **Workflow management:** move applications between Pending, Under Review, Approved, and Rejected with guardrails
- **Issue detection:** scan for inconsistent records that block workflow completion
- **Verification correction:** safely reset a specific verified-without-date inconsistency
- **Audit logging:** record what changed, when, and why (in memory for the session)
- **SQL illustration:** standalone transactional script showing the same correction in a hypothetical database
- **Unit testing:** validation, invalid inputs, workflow transitions, and correction behavior

## Technology stack

- VB.NET
- .NET 8
- Console application
- Optional minimal WinForms UI (Windows)
- In-memory storage
- MSTest

No database server, Docker, or dependency injection container is required to run the app.

## Running the application

### Console UI

From the `EnergyAssistanceValidator` solution folder:

```bash
dotnet run --project EnergyAssistanceValidator
```

From the parent `CodeSampleJAI` folder:

```bash
dotnet run --project .\EnergyAssistanceValidator\EnergyAssistanceValidator
```

### WinForms UI (Windows)

From the solution folder:

```bash
dotnet run --project EnergyAssistanceValidator.WinForms
```

The WinForms project is a simplified UI focused on the troubleshooting demo:
Find Issues → Validate → Correct Issue → Mark Verified → Approve → View Audit.
Create/update/search remain in the console app.

If WinForms does not open, close any running console/`EnergyAssistanceValidator` process first, then run the command again and check the taskbar.


### Console menu options

1. View all applications
2. Search applications
3. Create application
4. Update application
5. Validate an application
6. Find inconsistent applications
7. Change application status
8. Mark income verified
9. Correct verification issue
10. View audit history
11. Exit

## Running the unit tests

```bash
dotnet test EnergyAssistanceValidator.sln
```

## Simulated client-reported issue

A fictional caseworker reports that application **1002** cannot continue through the income verification workflow:

- `IncomeVerified = True`
- `VerificationDate` is missing
- `Status = Under Review`

Because the data is inconsistent, workflow moves such as approval are blocked until the issue is corrected and income is verified properly.

### Suggested troubleshooting demo

1. Find inconsistent applications (see 1002 and 1005)
2. Try to approve 1002 → blocked
3. Correct verification issue on 1002 (resets `IncomeVerified` to `False`; does not invent a date)
4. Mark income verified (sets flag + verification date together)
5. Change status to Approved
6. View audit history

## How correction works

1. Confirm the application exists and is not finalized
2. Confirm the specific inconsistency exists
3. Ask for user confirmation
4. Reset only `IncomeVerified` to `False`
5. Write an audit entry
6. Require normal verification before approval


