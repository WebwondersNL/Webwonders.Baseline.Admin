# Admin Test Site

Local Umbraco site for developing and testing the `Webwonders.Baseline.Admin` package.

## Running the site

```bash
cd testsite
dotnet run
```

Then visit `https://localhost:44363/umbraco`.

## Backoffice login

| Field    | Value                |
|----------|----------------------|
| Email    | admin@example.com    |
| Password | adminpassword123!    |

## Notes

- Uses SQLite; the database is created on first run (unattended install, Development only)
- The package is referenced as a project reference, so changes to `src/` are reflected immediately on rebuild
- `SampleSettings/` contains example settings classes that register themselves in the Admin section
