# Multi-branch Regression

For an idempotent Development-only seed and authentication-service verification, run:

```powershell
dotnet run --project backend/src/KaifacSalon.Api/KaifacSalon.Api.csproj --configuration Release -- --seed-multi-branch-smoke
```

This creates `SMOKE2` only when missing, grants the active owner access, preserves the configured default branch, switches to the smoke branch with a newly issued token, and proves that an unassigned random branch is rejected. The command refuses to run outside `Development`.

Run the API, sign in with an account assigned to at least two active branches, and expose its token only through the process environment:

```powershell
$env:KAIFAC_SMOKE_ACCESS_TOKEN = '<token>'
.\scripts\test-multi-branch.ps1 -AllowUntrustedCertificate
```

The suite verifies the accessible branch list, current branch claim, token rotation, protected context propagation, and rejection of an unassigned branch. The token is never printed.

Browser regression must additionally verify that switching the global Admin branch remounts Appointments and Inventory on the selected branch, and that POS discards an in-progress bill only after confirmation before switching securely.
