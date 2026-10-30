# Database V5

`init-db.sql` contains the schema from `scriptdbV5.txt`.
`seed-real-data.sql` contains its complete master data, including specializations,
curricula, courses, curriculum courses and course tags.

For a fresh development database, run schema first, then seed:

```powershell
psql -v ON_ERROR_STOP=1 -f deploy/init-db.sql -f deploy/seed-real-data.sql -f deploy/seed-5users-comprehensive-activity.sql
```

These are initialization scripts, not a migration from V4. `CREATE TABLE IF NOT EXISTS`
does not add or rename columns on an existing table. Use the database already upgraded
to V5 or prepare a separate migration before applying this to an older database.
The seed includes demo accounts and updates master data.

Content study-material requests and responses now use `courseId` (including the
upload form and list query), replacing `courseNodeId`. The Postman collection is updated.
Profile academic information includes nullable `specializationId`, and communication
broadcast requests include nullable `targetSpecializationId`.

PostgreSQL regression tests create and remove their own randomly named databases:

```powershell
$env:TEST_POSTGRES_ADMIN = 'Host=127.0.0.1;Port=5432;Database=postgres;Username=postgres;Password=YOUR_TEST_PASSWORD'
dotnet test services/content-service/Content.Tests/Content.Tests.csproj
dotnet test services/taxonomy-service/Taxonomy.Tests/Taxonomy.Tests.csproj
```

Use a local test PostgreSQL account with permission to create databases.
