# Database backups

Zipped database backups are stored in this folder.

## SitAndDrive.zip

A full SQL Server backup (`SitAndDrive.bak`) of a new database created on 06.12.2026 from all 21 migrations up to `NoShowAndActualReturnDate`, with the development seed:

- the company, the branch "Sarajevo - Centar", the country, manufacturers, models and 8 cars (data in Bosnian);
- test users `admin@sitdrive.ba` (admin) and `customer@sitdrive.ba` (customer);
- currencies (KM as the base, EUR with the fixed rate 1.95583) and approximate rates for USD, CHF, GBP and RSD;
- demo rentals of the test customer, dated from 06.12.2026: four finished rentals with invoices and their return days (paid in KM and in EUR, one partial refund, one review), an approved rental that can be closed, a reservation the customer did not pick up, and a pending, a cancelled and a rejected reservation.

It has no car photos. The table `BackgroundJobRuns` has the one run of the background job from that first start.

## Restore

1. Unzip `SitAndDrive.zip`.
2. Restore it in SQL Server Management Studio (Databases → Restore Database → Device → `SitAndDrive.bak`), or with:

```sql
RESTORE DATABASE [SitAndDrive] FROM DISK = N'C:\path\to\SitAndDrive.bak' WITH REPLACE,
  MOVE 'SitAndDrive' TO N'C:\path\to\SitAndDrive.mdf',
  MOVE 'SitAndDrive_log' TO N'C:\path\to\SitAndDrive_log.ldf';
```

3. Restored to LocalDB as `SitAndDrive`, it is the database `appsettings.Development.json` already uses. Anywhere else, point the API to it through the `ConnectionStrings__Main` environment variable.
